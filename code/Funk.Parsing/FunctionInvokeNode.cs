namespace Funk.Parsing
{
    public record FunctionInvokeNode(
        string Name,
        IReadOnlyList<FunctionEvaluationNode>? Parameters);
}