using Funk.Parsing;
using Funk.Runtime.Functions;
using Funk.Runtime.Types;
using System.Collections.Immutable;

namespace Funk.Runtime
{
    internal partial class DynamicExecutionPlan
    {
        #region Inner types
        private record FunctionPlanEntry(
            //  Declared parameters for this function
            IImmutableList<FunctionParameterDeclaration> Parameters,
            FunctionEvaluationBase Function);

        private record PlanEntry(
            //  Each function name the entry function sees, mapped to 
            VisibilityMap VisibilityMap,
            FunctionPlanEntry? FunctionPlan,
            FunkTypeBase? FunkType);

        private record ModuleVisibilityMap(
            VisibilityMap ExportedFunctionMap,
            VisibilityMap ResultingVisibilityMap);
        #endregion

        //  Map module names to a visibility map
        private readonly IReadOnlyDictionary<string, VisibilityMap> _moduleMap;
        private readonly List<PlanEntry> _planEntries = new(32);

        #region Constructors
        public DynamicExecutionPlan(
            IEnumerable<string> defaultModules,
            IReadOnlyDictionary<string, ModuleNode> moduleNodeMap,
            AdHocScriptNode script)
        {
            var defaultModuleNameSet = defaultModules.ToHashSet();
            var defaultModuleNodes = defaultModules
                .Select(n => moduleNodeMap[n])
                .ToArray();

            //  The ad hoc script is always the first entry in the plan
            AddPlanEntry(
                ImmutableList<FunctionParameterDeclaration>.Empty,
                VisibilityMap.EmptyMap,
                new AstFunctionEvaluation(
                    script.ImportStatements,
                    script.DeclarationStatements,
                    script.FunctionEvaluation!));
            //  Deal with default modules
            if (defaultModuleNodes.SelectMany(n => n.ImportStatements).Any())
            {
                throw new InvalidDataException("Default modules can't have import statements");
            }
            var defaultModulesVisibilityMap = CreateEntriesForDeclarations(
                defaultModuleNodes
                .SelectMany(n => n.DeclarationStatements),
                VisibilityMap.EmptyMap).ExportedFunctionMap;

            //  Override ad hoc script entry with the default modules visibility map
            _planEntries[0] = _planEntries[0] with { VisibilityMap = defaultModulesVisibilityMap };
            //  Load the rest of the modules
            var moduleNodeMapWithoutDefaults = moduleNodeMap
                .Where(p => !defaultModuleNameSet.Contains(p.Key))
                .ToDictionary();

            _moduleMap = LoadModules(moduleNodeMapWithoutDefaults, defaultModulesVisibilityMap);
        }

        private IReadOnlyDictionary<string, VisibilityMap> LoadModules(
            IReadOnlyDictionary<string, ModuleNode> moduleNodeMap,
            VisibilityMap defaultModulesVisibilityMap)
        {
            var moduleMap = new Dictionary<string, VisibilityMap>(moduleNodeMap.Count);

            //  We take them in any order but then load the dependencies of each first
            foreach (var moduleName in moduleNodeMap.Keys)
            {   //  Might have been loaded as a dependency of another module
                if (!moduleMap.ContainsKey(moduleName))
                {
                    LoadModule(moduleName, moduleMap, moduleNodeMap, defaultModulesVisibilityMap);
                }
            }

            return moduleMap;
        }

        private void LoadModule(
            string moduleName,
            IDictionary<string, VisibilityMap> moduleMap,
            IReadOnlyDictionary<string, ModuleNode> moduleNodeMap,
            VisibilityMap defaultModulesVisibilityMap)
        {
            var moduleNode = moduleNodeMap[moduleName];
            var visibleFunctionMap = defaultModulesVisibilityMap;

            //  Are all dependent modules loaded?
            foreach (var importStatement in moduleNode.ImportStatements)
            {
                if (!moduleMap.ContainsKey(importStatement.ModuleName))
                {
                    LoadModule(
                        importStatement.ModuleName,
                        moduleMap,
                        moduleNodeMap,
                        defaultModulesVisibilityMap);
                }
                visibleFunctionMap = visibleFunctionMap.Merge(moduleMap[importStatement.ModuleName]);
            }
            //  Load the functions in the module
            CreateEntriesForDeclarations(moduleNode.DeclarationStatements, visibleFunctionMap);
        }
        #endregion

        public int PlanCount => _planEntries.Count;

        public FunctionEvaluationBase Evaluate()
        {
            return EvaluateInternal(0).FunctionPlan!.Function;
        }

        #region EvaluateInternal
        private PlanEntry EvaluateInternal(int index)
        {
            var planEntry = _planEntries[index];

            if (planEntry.FunctionPlan != null)
            {
                if (planEntry.FunctionPlan.Function.FunctionLevel
                    == FunctionLevel.AbstractSyntaxTree)
                {   //  First convert, create sub entries and augment visibility map
                    //  with local imports
                    planEntry = ConvertToCoreRepresentation(planEntry);
                    _planEntries[index] = planEntry;
                }

                var parameterMap = planEntry.FunctionPlan!.Parameters
                    .ToDictionary(p => p.Name);
                var evaluatedFunction = EvaluateInternal(
                    planEntry.FunctionPlan!.Function,
                    parameterMap,
                    planEntry.VisibilityMap);

                planEntry = new PlanEntry(
                    planEntry.VisibilityMap,
                    new(planEntry.FunctionPlan.Parameters, evaluatedFunction),
                    null);
                _planEntries[index] = planEntry;
            }
            else if (planEntry.FunkType != null)
            {
                throw new NotImplementedException();
            }
            else
            {
                throw new NotSupportedException();
            }

            return planEntry;
        }

        private FunctionEvaluationBase EvaluateInternal(
            FunctionEvaluationBase function,
            IReadOnlyDictionary<string, FunctionParameterDeclaration> parameterMap,
            VisibilityMap visibilityMap)
        {
            if (function.FunctionLevel >= FunctionLevel.Evaluation)
            {
                if (function.FunctionLevel >= FunctionLevel.AbstractSyntaxTree)
                {
                    throw new NotSupportedException("Should be core representation by now");
                }
                var boundFunction = function.Visit(
                    p => p,
                    ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                    unbound => EvaluateInternal(
                        BindFunction(unbound, visibilityMap, parameterMap),
                        parameterMap,
                        visibilityMap),
                    boundFunction => EvaluateInternal(
                        EvaluateFunction(boundFunction),
                        parameterMap,
                        visibilityMap),
                    boundParameter => boundParameter);

                return boundFunction;
            }
            else
            {
                return function;
            }
        }

        private PlanEntry ConvertToCoreRepresentation(PlanEntry planEntry)
        {
            var ast = (AstFunctionEvaluation)planEntry.FunctionPlan!.Function;
            var evaluation = CoreRepresentationFactory.CreateEvaluation(ast.FunctionEvaluation);
            //  Imports
            var visibilityMaps = ast.ImportStatements
                .Select(i => i.ModuleName)
                .Select(n => _moduleMap[n])
                .Prepend(planEntry.VisibilityMap);
            var newVisibleMap = CreateEntriesForDeclarations(
                ast.Declarations,
                VisibilityMap.Merge(visibilityMaps)).ResultingVisibilityMap;

            //  Override entry
            planEntry = new PlanEntry(
                newVisibleMap,
                new(planEntry.FunctionPlan.Parameters, evaluation),
                null);

            return planEntry;
        }

        private FunctionEvaluationBase BindFunction(
            UnboundFunctionEvaluation unbound,
            VisibilityMap visibilityMap,
            IReadOnlyDictionary<string, FunctionParameterDeclaration> parameterMap)
        {
            //  Bind a name to a declared parameter
            if (parameterMap.TryGetValue(unbound.FunctionName, out var parameter))
            {
                if (unbound.Parameters == null || unbound.Parameters.Count == 0)
                {
                    return new BoundParameterEvaluation(parameter.Name);
                }
                else
                {
                    throw new FunkException(
                        $"Unbound function '{unbound.FunctionName}' is a parameter and " +
                        $"can't take parameters");
                }
            }
            //  Bind a name to a declared function
            else if (visibilityMap.Map.TryGetValue(unbound.FunctionName, out var indexStack))
            {
                if (indexStack.IsEmpty)
                {
                    throw new InvalidOperationException("Stack should never be empty");
                }
                else
                {
                    var functionIndex = indexStack.Peek();

                    return new BoundFunctionEvaluation(functionIndex, unbound.Parameters);
                }
            }
            else
            {
                throw new FunkException(
                    $"Function '{unbound.FunctionName}' is not defined in the current scope");
            }
        }

        private FunctionEvaluationBase EvaluateFunction(BoundFunctionEvaluation bound)
        {
            var referencedEntry = EvaluateInternal(bound.FunctionIndex);

            if (bound.ParameterValues == null || bound.ParameterValues.Count == 0)
            {
                return referencedEntry.FunctionPlan!.Function;
            }
            else
            {   //  Actually evaluate, i.e. substitute parameters
                if (bound.ParameterValues.Count != referencedEntry.FunctionPlan!.Parameters.Count)
                {
                    throw new FunkException(
                        $"Function at index {bound.FunctionIndex} expects " +
                        $"{referencedEntry.FunctionPlan!.Parameters.Count} parameters, but " +
                        $"was called with {bound.ParameterValues.Count}");
                }
                else
                {
                    var parameterMap = referencedEntry.FunctionPlan!.Parameters
                        .Select(p => p.Name)
                        .Zip(
                        bound.ParameterValues,
                        (name, value) => KeyValuePair.Create(name, value))
                        .ToDictionary();
                    var evaluatedFunction = referencedEntry.FunctionPlan!.Function.Visit(
                        p => p,
                        ast => ast,
                        unbound => unbound,
                        boundFunction => boundFunction,
                        boundParameter => parameterMap[boundParameter.ParameterName]);

                    return evaluatedFunction;
                }
            }
        }
        #endregion

        #region AddPlanEntry
        private int AddPlanEntry(
            IImmutableList<FunctionParameterDeclaration> parameters,
            VisibilityMap visibleMap,
            FunctionEvaluationBase function)
        {
            var count = PlanCount;

            _planEntries.Add(new PlanEntry(visibleMap, new(parameters, function), null));

            return count;
        }

        private int AddPlanEntry(VisibilityMap visibleMap, FunkTypeBase funkType)
        {
            var count = PlanCount;

            _planEntries.Add(new PlanEntry(visibleMap, null, funkType));

            return count;
        }
        #endregion

        private ModuleVisibilityMap CreateEntriesForDeclarations(
            IEnumerable<DeclarationNode> declarationNodes,
            VisibilityMap visibilityMap)
        {
            var exportedFunctionMap = VisibilityMap.EmptyMap;

            foreach (var declaration in declarationNodes)
            {
                (var entryIndex, var entryName) = CreateEntryForDeclaration(
                    visibilityMap,
                    declaration);

                //  Add that reference for the next function
                visibilityMap = visibilityMap.AddMapping(
                    entryName,
                    entryIndex);
                //  Add to exported functions
                if (!declaration.IsPrivate)
                {
                    exportedFunctionMap = exportedFunctionMap.AddMapping(
                        entryName,
                        entryIndex);
                }
            }

            return new(exportedFunctionMap, visibilityMap);
        }

        private (int entryIndex, string entryName) CreateEntryForDeclaration(
            VisibilityMap visibilityMap,
            DeclarationNode declaration)
        {
            if (declaration.FunctionDeclarationStatement != null)
            {
                var functionDeclaration = declaration.FunctionDeclarationStatement;
                var parameters = functionDeclaration.Parameters
                    .Select(p => new FunctionParameterDeclaration(
                        p.Id,
                        p.Type == null ? null : CoreRepresentationFactory.CreateFunkType(p.Type)))
                    .ToImmutableArray();
                var function = new AstFunctionEvaluation(
                    functionDeclaration.Body.ImportStatements,
                    functionDeclaration.Body.DeclarationStatements,
                    functionDeclaration.Body.FunctionEvaluation);
                var newEntryIndex = AddPlanEntry(parameters, visibilityMap, function);

                return (newEntryIndex, functionDeclaration.Name);
            }
            else if (declaration.TypeDeclarationStatement != null)
            {
                if (declaration.TypeDeclarationStatement.NativeTypeDeclarationStatement != null)
                {
                    var name =
                        declaration.TypeDeclarationStatement.NativeTypeDeclarationStatement.Name;
                    var funkType = CreateFunkType(name);
                    var newEntryIndex = AddPlanEntry(visibilityMap, funkType);

                    return (newEntryIndex, name);
                }
                else if (declaration.TypeDeclarationStatement.NativeTypeDeclarationStatement != null)
                {
                    throw new NotImplementedException();
                }
                else
                {
                    throw new NotSupportedException();
                }
            }
            else
            {
                throw new NotSupportedException(
                    "Declaration node must have either a function or type declaration");
            }
        }

        private FunkTypeBase CreateFunkType(string typeName)
        {
            switch (typeName)
            {
                case "integer":
                    return new IntegerNativeType();
                default:
                    throw new FunkException($"Type '{typeName}' is not supported");
            }
        }
    }
}