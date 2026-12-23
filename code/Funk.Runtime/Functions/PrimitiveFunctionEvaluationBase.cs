using System;

namespace Funk.Runtime.Functions
{
    public abstract class PrimitiveFunctionEvaluationBase : FunctionEvaluationBase
    {
        public override FunctionLevel FunctionLevel => FunctionLevel.Primitive;

        public abstract object Value { get; }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluationBase, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundFunctionVisitor,
            Func<BoundParameterEvaluation, T> boundParameterVisitor)
        {
            return primitiveVisitor(this);
        }
    }
}