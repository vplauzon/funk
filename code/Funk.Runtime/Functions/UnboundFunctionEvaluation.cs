using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Functions
{
    public class UnboundFunctionEvaluation : FunctionEvaluationBase
    {
        public UnboundFunctionEvaluation(
            string functionName,
            IEnumerable<FunctionEvaluationBase>? parameters)
        {
            FunctionName = functionName;
            Parameters = parameters?.ToArray();
        }

        public override FunctionLevel FunctionLevel => FunctionLevel.UnboundFunction;

        public string FunctionName { get; }

        public IReadOnlyList<FunctionEvaluationBase>? Parameters { get; }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluationBase, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundFunctionVisitor,
            Func<BoundParameterEvaluation, T> boundParameterVisitor)
        {
            return unboundVisitor(this);
        }

        public override string ToScriptText()
        {
            return $"<Unbound> {FunctionName}";
        }
    }
}