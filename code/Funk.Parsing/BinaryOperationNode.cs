namespace Funk.Parsing
{
    public record BinaryOperationNode(
        BinaryOperator Operator,
        FunctionEvaluationNode Left,
        FunctionEvaluationNode Right);
}