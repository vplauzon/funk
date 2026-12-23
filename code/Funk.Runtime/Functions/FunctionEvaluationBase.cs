using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Functions
{
    public abstract class FunctionEvaluationBase
    {
        public abstract T Visit<T>(
            Func<PrimitiveFunctionEvaluationBase, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundFunctionVisitor,
            Func<BoundParameterEvaluation, T> boundParameterVisitor);

        public abstract FunctionLevel FunctionLevel { get; }

        public abstract string ToScriptText();

        public override string ToString()
        {
            return ToScriptText();
        }
    }
}