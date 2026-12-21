namespace Funk.Parsing
{
    public record TypeDeclarationNode(
        string Name,
        TypeExpressionNode TypeExpression);
}