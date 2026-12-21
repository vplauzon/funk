namespace Funk.Parsing
{
    public record AdHocScriptNode(
        IReadOnlyList<ImportStatementNode> ImportStatements,
        IReadOnlyList<DeclarationNode> DeclarationStatements,
        FunctionEvaluationNode? FunctionEvaluation);
}