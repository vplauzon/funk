using Funk.Parsing;

namespace Funk.Runtime.Core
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
                    .Select(p => CreateEvaluation(p.FunctionEvaluation)));
            }
            else
            {
                throw new NotImplementedException();
            }
        }
    }
}