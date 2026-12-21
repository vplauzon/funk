namespace Funk.Parsing
{
    public record FunctionBodyNode(
        IReadOnlyList<ImportStatementNode> ImportStatements,
        IReadOnlyList<DeclarationNode> DeclarationStatements,
        FunctionEvaluationNode FunctionEvaluation);
}