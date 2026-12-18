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

            return EvaluateInternal(index);
        }

        private FunctionEvaluationBase EvaluateInternal(int index)
        {
            return EvaluateInternal(index, _planEntries[index].Function);
        }

        private FunctionEvaluationBase EvaluateInternal(int index, FunctionEvaluationBase function)
        {
            if (function.FunctionLevel >= FunctionLevel.Evaluation)
            {
                if (function is AstFunctionEvaluation astFunctionEvaluation)
                {
                    function = ConvertToCoreRepresentation(index, astFunctionEvaluation);
                }
                if (function.FunctionLevel >= FunctionLevel.UnboundFunction)
                {
                    function = BindFunctions(index, function);
                }
                if (function.FunctionLevel >= FunctionLevel.Evaluation)
                {
                    function = EvaluateFunctions(index, function);
                }

                return _planEntries[index].Function;
            }
            else
            {
                return function;
            }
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

        private FunctionEvaluationBase ConvertToCoreRepresentation(
            int index,
            AstFunctionEvaluation ast)
        {
            var evaluation = CoreRepresentationFactory.CreateEvaluation(ast.FunctionEvaluation);
            var planEntry = _planEntries[index];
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
            _planEntries[index] = new PlanEntry(
                planEntry.Parameters,
                visibleFunctionMap,
                evaluation);

            return evaluation;
        }

        #region Bind functions
        private FunctionEvaluationBase BindFunctions(int index, FunctionEvaluationBase function)
        {
            var planEntry = _planEntries[index];
            var boundFunction = function.Visit(
                p => p,
                ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                unbound => BindFunction(unbound, planEntry.VisibleFunctionMap),
                bound => bound);

            //  Override entry
            _planEntries[index] = new PlanEntry(
                planEntry.Parameters,
                _planEntries[index].VisibleFunctionMap,
                boundFunction);

            return boundFunction;
        }

        private FunctionEvaluationBase BindFunction(
            UnboundFunctionEvaluation unbound,
            IImmutableDictionary<string, IImmutableStack<int>> visibleFunctionMap)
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
            else
            {
                throw new FunkException(
                    $"Function '{unbound.FunctionName}' is not defined in the current scope");
            }
        }
        #endregion

        #region Evaluate Functions
        private FunctionEvaluationBase EvaluateFunctions(
            int index,
            FunctionEvaluationBase function)
        {
            var planEntry = _planEntries[index];
            var evaluatedFunction = planEntry.Function.Visit(
                p => p,
                ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                unbound => throw new InvalidOperationException(
                    "Shouldn't have unbound functions at this point"),
                bound => EvaluateFunctions(bound));

            //  Override entry
            _planEntries[index] = new PlanEntry(
                planEntry.Parameters,
                _planEntries[index].VisibleFunctionMap,
                evaluatedFunction);

            return evaluatedFunction;
        }

        private FunctionEvaluationBase EvaluateFunctions(
            BoundFunctionEvaluation bound)
        {
            var referencedFunction = EvaluateInternal(bound.FunctionIndex);

            if (bound.Parameters == null || bound.Parameters.Count == 0)
            {
                return referencedFunction;
            }
            else
            {   //  Actually evaluate, i.e. substitute parameters
                throw new NotImplementedException();
            }
        }
        #endregion
    }
}