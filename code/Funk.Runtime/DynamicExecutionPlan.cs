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

        private readonly string[] _nativeModules;
        private readonly List<PlanEntry> _planEntries = new(32);

        public DynamicExecutionPlan(IEnumerable<string> nativeModules, AdHocScriptNode script)
        {
            _nativeModules = nativeModules.ToArray();
            AddPlanEntry(
                ImmutableList<FunctionParameterDeclaration>.Empty,
                ImmutableDictionary<string, IImmutableStack<int>>.Empty,
                new AstFunctionEvaluation(
                    script.ImportStatements,
                    script.FunctionDeclarations,
                    script.FunctionEvaluation!.FunctionEvaluation));
        }

        public int PlanCount => _planEntries.Count;

        public FunctionEvaluationBase Evaluate(int index)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(index, 0, nameof(index));
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(
                index, _planEntries.Count, nameof(index));

            if (_planEntries[index].Function.FunctionLevel >= FunctionLevel.AbstractSyntaxTree)
            {
                ConvertToCoreRepresentation(index);
            }
            if (_planEntries[index].Function.FunctionLevel >= FunctionLevel.UnboundFunction)
            {
                BindFunctions(index);
            }
            if (_planEntries[index].Function.FunctionLevel >= FunctionLevel.Evaluation)
            {
                EvaluateFunctions(index);
            }

            return _planEntries[index].Function;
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

        private void ConvertToCoreRepresentation(int index)
        {
            if (_planEntries[index].Function is AstFunctionEvaluation ast)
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
            }
            else
            {
                throw new InvalidOperationException("Sub AST?");
            }
        }

        private void BindFunctions(int index)
        {
            var planEntry = _planEntries[index];
            var boundFunction = planEntry.Function.Visit(
                p => p,
                ast => throw new InvalidOperationException("Shouldn't have AST at this point"),
                unbound => BindFunction(unbound, planEntry.VisibleFunctionMap),
                bound => bound);

            //  Override entry
            _planEntries[index] = new PlanEntry(
                planEntry.Parameters,
                _planEntries[index].VisibleFunctionMap,
                boundFunction);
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

        private void EvaluateFunctions(int index)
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
        }

        private FunctionEvaluationBase EvaluateFunctions(
            BoundFunctionEvaluation bound)
        {
            var referencedFunction = Evaluate(bound.FunctionIndex);

            if (bound.Parameters == null || bound.Parameters.Count == 0)
            {
                return referencedFunction;
            }
            else
            {
                throw new NotImplementedException();
            }
        }
    }
}