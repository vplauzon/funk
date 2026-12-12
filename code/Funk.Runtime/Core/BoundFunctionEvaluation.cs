using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Core
{
    public class BoundFunctionEvaluation : FunctionEvaluationBase
    {
        internal BoundFunctionEvaluation(int functionIndex)
        {
            FunctionIndex = functionIndex;
        }

        public override FunctionLevel FunctionLevel =>  FunctionLevel.Evaluation;

        public int FunctionIndex { get; }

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