namespace Funk.Parsing
{
    public record DeclarationNode(
        FunctionDeclarationNode FunctionDeclarationStatement,
        TypeDeclarationNode TypeDeclarationStatement)
    {
        public bool IsPrivate => true;
    }
}