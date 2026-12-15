namespace Funk.Parsing
{
    public record FunctionEvaluationNode(
        PrimitiveNode? Primitive = null,
        BinaryOperationNode? BinaryOperation = null,
        FunctionInvokeNode? FunctionInvoke = null,
        FunctionEvaluationNode? Parenthesis = null,
        ParameterAccessNode? ParameterAccess = null,
        IfNode? If = null);
}