using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Functions
{
    public class BoundParameterEvaluation : FunctionEvaluationBase
    {
        internal BoundParameterEvaluation(string parameterName)
        {
            ParameterName = parameterName;
        }

        public override FunctionLevel FunctionLevel =>  FunctionLevel.Evaluation;

        public string ParameterName { get; }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluationBase, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundFunctionVisitor,
            Func<BoundParameterEvaluation, T> boundParameterVisitor)
        {
            return boundParameterVisitor(this);
        }

        public override string ToScriptText()
        {
            return ParameterName;
        }
    }
}