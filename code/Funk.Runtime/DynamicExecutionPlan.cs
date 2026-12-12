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
                ExplodeFunctions(index);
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

        private void ExplodeFunctions(int index)
        {
            _planEntries[index].Function.Visit(
                p => p,
                ast => ConvertToCoreRepresentation(index, ast),
                unbound => unbound,
                bound => bound);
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
    }
}