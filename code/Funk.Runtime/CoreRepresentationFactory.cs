using Funk.Parsing;
using Funk.Runtime.Functions;
using Funk.Runtime.Types;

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
                    return new IntegerFunctionEvaluation(node.Primitive.Integer.Value);
                }
                else if (node.Primitive.Real != null)
                {
                    return new RealFunctionEvaluation(node.Primitive.Real.Value);
                }
                else if (node.Primitive.String != null)
                {
                    return new StringFunctionEvaluation(node.Primitive.String);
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

        public static FunkTypeBase CreateFunkType(TypeExpressionNode node)
        {
            if (node.Name != null)
            {
                return new UnboundFunkType(node.Name);
            }
            else if (node.TypeDisjunction != null)
            {
                throw new NotImplementedException();
            }
            else
            {
                throw new NotSupportedException();
            }
        }
    }
}