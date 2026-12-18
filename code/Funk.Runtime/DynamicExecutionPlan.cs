using Funk.Parsing;
using Funk.Runtime.Core;
using System.Collections.Immutable;

namespace Funk.Runtime
{
    internal class DynamicExecutionPlan
    {
        #region Inner types
        private record PlanEntry(
            IImmutableList<FunctionParameterDeclaration> Parameters,
            IImmutableDictionary<string, IImmutableStack<int>> VisibleFunctionMap,
            FunctionEvaluationBase Function);
        #endregion

        private readonly string[] _defaultModules;
        //private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, IImmutableStack<int>>> _moduleMap;
        private readonly List<PlanEntry> _planEntries = new(32);

        public DynamicExecutionPlan(
            IEnumerable<string> defaultModules,
            IReadOnlyDictionary<string, ModuleNode> moduleMap,
            AdHocScriptNode script)
        {
            _defaultModules = defaultModules.ToArray();
            //_moduleMap = moduleMap.ToDictionary();
            AddPlanEntry(
                ImmutableList<FunctionParameterDeclaration>.Empty,
                ImmutableDictionary<string, IImmutableStack<int>>.Empty,
                new AstFunctionEvaluation(
                    script.ImportStatements,
                    script.FunctionDeclarations,
                    script.FunctionEvaluation!));
        }

        public int PlanCount => _planEntries.Count;

        public FunctionEvaluationBase Evaluate(int index)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(index, 0, nameof(index));
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(
                index, _planEntries.Count, nameof(index));

            return EvaluateInternal(index).Function;
        }

        private PlanEntry EvaluateInternal(int index)
        {
            return EvaluateInternal(index, _planEntries[index]);
        }

        private PlanEntry EvaluateInternal(int index, PlanEntry planEntry)
        {
            if (planEntry.Function.FunctionLevel >= FunctionLevel.Evaluation)
            {
                if (planEntry.Function.FunctionLevel >= FunctionLevel.AbstractSyntaxTree)
                {
                    planEntry = ConvertToCoreRepresentation(index, planEntry);
                }
                if (planEntry.Function.FunctionLevel >= FunctionLevel.UnboundFunction)
                {
                    planEntry = BindFunctions(index, planEntry);
                }
                if (planEntry.Function.FunctionLevel >= FunctionLevel.Evaluation)
                {
                    planEntry = EvaluateFunctions(index, planEntry);
                }
            }

            return planEntry;
        }

        private int AddPlanEntry(
            IImmutableList<FunctionParameterDeclaration> parameters,
            IImmutableDictionary<string, IImmutableStack<int>> visibleFunctionMap,
            FunctionEvaluationBase function)
        {
            var count = PlanCount;

            _planEntries.Add(new PlanEntry(parameters, visibleFunctionMap, function));

            return count;
        }

        private PlanEntry ConvertToCoreRepresentation(
            int index,
            PlanEntry planEntry)
        {
            var ast = (AstFunctionEvaluation)planEntry.Function;
            var evaluation = CoreRepresentationFactory.CreateEvaluation(ast.FunctionEvaluation);
            var visibleFunctionMap = planEntry.VisibleFunctionMap;

            //  TODO:  deal with import - module
            //ast.ImportStatements

            //  Create a new entry for each function declaration
            foreach (var declaration in ast.FunctionDeclarations)
            {
                var parameters = declaration.Parameters
                    .Select(p => new FunctionParameterDeclaration(p.Id))
                    .ToImmutableArray();
                var function = new AstFunctionEvaluation(
                    declaration.Body.ImportStatements,
                    declaration.Body.FunctionDeclarations,
                    declaration.Body.FunctionEvaluation);
                var newEntryIndex = AddPlanEntry(parameters, visibleFunctionMap, function);

                //  Add that reference for the next function
                if (visibleFunctionMap.TryGetValue(declaration.Name, out var stack))
                {
                    visibleFunctionMap = visibleFunctionMap.SetItem(
                        declaration.Name,
                        stack.Push(newEntryIndex));
                }
                else
                {
                    visibleFunctionMap = visibleFunctionMap.SetItem(
                        declaration.Name,
                        ImmutableStack.Create(newEntryIndex));
                }
            }
            //  Override entry
            planEntry = new PlanEntry(
                planEntry.Parameters,
                visibleFunctionMap,
                evaluation);
            _planEntries[index] = planEntry;

            return planEntry;
        }

        #region Bind functions
        private PlanEntry BindFunctions(int index, PlanEntry planEntry)
        {
            var parameterMap = planEntry.Parameters
                .ToDictionary(p => p.Name);
            var boundFunction = planEntry.Function.Visit(
                p => p,
                ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                unbound => BindFunction(unbound, planEntry.VisibleFunctionMap, parameterMap),
                boundFunction => boundFunction,
                boundParameter => boundParameter);

            //  Override entry
            planEntry = new PlanEntry(
                planEntry.Parameters,
                _planEntries[index].VisibleFunctionMap,
                boundFunction);
            _planEntries[index] = planEntry;

            return planEntry;
        }

        private FunctionEvaluationBase BindFunction(
            UnboundFunctionEvaluation unbound,
            IImmutableDictionary<string, IImmutableStack<int>> visibleFunctionMap,
            IDictionary<string, FunctionParameterDeclaration> parameterMap)
        {
            if (visibleFunctionMap.TryGetValue(unbound.FunctionName, out var indexStack))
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
            else if (parameterMap.TryGetValue(unbound.FunctionName, out var parameter))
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
            else
            {
                throw new FunkException(
                    $"Function '{unbound.FunctionName}' is not defined in the current scope");
            }
        }
        #endregion

        #region Evaluate Functions
        private PlanEntry EvaluateFunctions(
            int index,
            PlanEntry planEntry)
        {
            var evaluatedFunction = planEntry.Function.Visit(
                p => p,
                ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                unbound => throw new InvalidOperationException(
                    "Shouldn't have unbound functions at this point"),
                boundFunction => EvaluateFunctions(boundFunction),
                boundParameter => boundParameter);

            //  Override entry
            planEntry = new PlanEntry(
                planEntry.Parameters,
                _planEntries[index].VisibleFunctionMap,
                evaluatedFunction);
            _planEntries[index] = planEntry;

            return planEntry;
        }

        private FunctionEvaluationBase EvaluateFunctions(BoundFunctionEvaluation bound)
        {
            var referencedEntry = EvaluateInternal(bound.FunctionIndex);

            if (bound.ParameterValues == null || bound.ParameterValues.Count == 0)
            {
                return referencedEntry.Function;
            }
            else
            {   //  Actually evaluate, i.e. substitute parameters
                if (bound.ParameterValues.Count != referencedEntry.Parameters.Count)
                {
                    throw new FunkException(
                        $"Function at index {bound.FunctionIndex} expects " +
                        $"{referencedEntry.Parameters.Count} parameters, but " +
                        $"was called with {bound.ParameterValues.Count}");
                }
                else
                {
                    var parameterMap = referencedEntry.Parameters.Select(p => p.Name).Zip(
                        bound.ParameterValues,
                        (name, value) => KeyValuePair.Create(name, value))
                        .ToDictionary();
                    var evaluatedFunction = referencedEntry.Function.Visit(
                        p => p,
                        ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                        unbound => throw new InvalidOperationException(
                            "Shouldn't have unbound functions at this point"),
                        boundFunction => boundFunction,
                        boundParameter => parameterMap[boundParameter.ParameterName]);

                    return evaluatedFunction;
                }
            }
        }
        #endregion
    }
}