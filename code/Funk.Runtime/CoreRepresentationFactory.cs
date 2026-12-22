using Funk.Parsing;
using Funk.Runtime.Functions;

namespace Funk.Runtime
{
    internal static class CoreRepresentationFactory
    {
        public static FunctionEvaluationBase CreateEvaluation(FunctionEvaluationNode node)
        {
            if (node.Primitive != null)
            {
                if (node.Primitive.Integer != null)
                {
                    return new PrimitiveFunctionEvaluation(node.Primitive.Integer.Value);
                }
                if (node.Primitive.Real != null)
                {
                    return new PrimitiveFunctionEvaluation(node.Primitive.Real.Value);
                }
                if (node.Primitive.String != null)
                {
                    return new PrimitiveFunctionEvaluation(node.Primitive.String);
                }
                else
                {
                    throw new NotSupportedException();
                }
            }
            else if (node.FunctionInvoke != null)
            {
                return new UnboundFunctionEvaluation(
                    node.FunctionInvoke.Name,
                    node.FunctionInvoke.Parameters?
                    .Select(fe => CreateEvaluation(fe)));
            }
            else
            {
                throw new NotImplementedException();
            }
        }
    }
}