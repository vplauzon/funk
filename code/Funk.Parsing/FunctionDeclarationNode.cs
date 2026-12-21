namespace Funk.Parsing
{
    public record FunctionDeclarationNode(
        bool IsPrivate,
        string Name,
        IReadOnlyList<FunctionParameterNode> Parameters,
        FunctionBodyNode Body);
}