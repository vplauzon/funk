using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Functions
{
    public class BoundFunctionEvaluation : FunctionEvaluationBase
    {
        internal BoundFunctionEvaluation(
            int functionIndex,
            IReadOnlyList<FunctionEvaluationBase>? parameterValues)
        {
            FunctionIndex = functionIndex;
            ParameterValues = parameterValues;
        }

        public override FunctionLevel FunctionLevel =>  FunctionLevel.Evaluation;

        public int FunctionIndex { get; }

        public IReadOnlyList<FunctionEvaluationBase>? ParameterValues { get; }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluationBase, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundFunctionVisitor,
            Func<BoundParameterEvaluation, T> boundParameterVisitor)
        {
            return boundFunctionVisitor(this);
        }

        public override string ToScriptText()
        {
            return "<Bound>";
        }
    }
}