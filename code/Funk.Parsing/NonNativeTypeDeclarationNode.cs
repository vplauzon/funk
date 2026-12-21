namespace Funk.Parsing
{
    public record NonNativeTypeDeclarationNode(
        string? Native,
        string Name,
        TypeExpressionNode TypeExpression);
}