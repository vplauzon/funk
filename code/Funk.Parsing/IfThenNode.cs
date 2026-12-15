namespace Funk.Parsing
{
    public record IfThenNode(
        FunctionEvaluationNode Condition,
        FunctionEvaluationNode ThenExpression);
}