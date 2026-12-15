using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Core
{
    public class BoundFunctionEvaluation : FunctionEvaluationBase
    {
        internal BoundFunctionEvaluation(
            int functionIndex,
            IReadOnlyList<FunctionEvaluationBase>? parameters)
        {
            FunctionIndex = functionIndex;
            Parameters = parameters;
        }

        public override FunctionLevel FunctionLevel =>  FunctionLevel.Evaluation;

        public int FunctionIndex { get; }

        public IReadOnlyList<FunctionEvaluationBase>? Parameters { get; }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluation, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundVisitor)
        {
            return boundVisitor(this);
        }

        public override string ToScriptText()
        {
            return "<Bound>";
        }
    }
}