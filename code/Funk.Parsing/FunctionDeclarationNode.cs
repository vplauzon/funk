namespace Funk.Parsing
{
    public record FunctionDeclarationNode(
        string Name,
        IReadOnlyList<FunctionParameterNode> Parameters,
        FunctionBodyNode Body);
}