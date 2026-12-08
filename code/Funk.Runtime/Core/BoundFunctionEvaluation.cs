using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Core
{
    public class BoundFunctionEvaluation : FunctionEvaluationBase
    {
        private readonly FunctionSignature _functionSignature;

        private readonly FunctionLibrary _functionBody;

        private readonly IFunctionLibrary _parentFunctionLibrary;

        internal BoundFunctionEvaluation(
            FunctionSignature functionSignature,
            FunctionLibrary functionBody,
            IFunctionLibrary parentFunctionLibrary)
        {
            _functionSignature = functionSignature;
            _functionBody = functionBody;
            _parentFunctionLibrary = parentFunctionLibrary;
        }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluation, T> primitiveVisitor,
            Func<NodeFunctionEvaluation, T> nodeVisitor,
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