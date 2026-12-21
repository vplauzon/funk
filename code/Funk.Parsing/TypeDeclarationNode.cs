namespace Funk.Parsing
{
    public record TypeDeclarationNode(
        NativeTypeDeclarationNode NativeTypeDeclarationStatement,
        NonNativeTypeDeclarationNode NonNativeTypeDeclarationStatement);
}