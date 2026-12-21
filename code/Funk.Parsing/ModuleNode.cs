namespace Funk.Parsing
{
    public record ModuleNode(
        IReadOnlyList<ImportStatementNode> ImportStatements,
        IReadOnlyList<DeclarationNode> DeclarationStatements);
}