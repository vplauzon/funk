using Funk.Parsing;
using Funk.Runtime.Core;
using System.Collections.Immutable;

namespace Funk.Runtime
{
    internal class FunctionLibrary
    {
        #region Inner types
        private class FunctionLibraryView : IFunctionLibrary
        {
            private readonly FunctionLibrary _proxiedLibrary;
            private readonly int _maxIndex;

            public FunctionLibraryView(FunctionLibrary proxiedLibrary, int maxIndex)
            {
                _proxiedLibrary = proxiedLibrary;
                _maxIndex = maxIndex;
            }

            BoundFunctionEvaluation IFunctionLibrary.GetFunctionDefinition(string functionName)
            {
                return _proxiedLibrary.GetFunctionDefinition(functionName, _maxIndex);
            }
        }

        private record FunctionDeclarationItem(
            int Index,
            FunctionSignature FunctionSignature,
            FunctionLibrary FunctionBody,
            IFunctionLibrary ParentFunctionLibrary);
        #endregion

        private readonly IFunctionLibrary? _parentLibrary;
        private readonly string[] _importModules;
        private readonly IDictionary<string, FunctionDeclarationItem> _functionDeclarationIndex;

        #region Constructors
        public FunctionLibrary(
            IEnumerable<string> defaultModuleNames,
            IEnumerable<ImportStatementNode> importStatements,
            IEnumerable<FunctionDeclarationNode> functionDeclarations,
            IFunctionLibrary? parentLibrary = null)
        {
            _parentLibrary = parentLibrary;
            _importModules = importStatements
                .Select(i => i.ModuleName)
                .Concat(defaultModuleNames)
                .Distinct()
                .ToArray();
            _functionDeclarationIndex = functionDeclarations
                .Index()
                .Select(p => new FunctionDeclarationItem(
                    p.Index,
                    new FunctionSignature(
                        p.Item.Name,
                        p.Item.Parameters
                        .Select(pn => new FunctionParameterDeclaration(pn.Id))
                        .ToImmutableList()),
                    new FunctionLibrary(
                        Array.Empty<string>(),
                        p.Item.Body.ImportStatements,
                        p.Item.Body.FunctionDeclarations),
                    GetFunctionLibraryView(p.Index)))
                .ToDictionary(i => i.FunctionSignature.Name);
        }
        #endregion

        public IFunctionLibrary GetFunctionLibraryView()
        {
            if (_functionDeclarationIndex.Count > 0)
            {
                var maxIndex = _functionDeclarationIndex.Values
                    .Max(i => i.Index);

                return GetFunctionLibraryView(maxIndex);
            }
            else
            {
                return GetFunctionLibraryView(-1);
            }
        }

        private IFunctionLibrary GetFunctionLibraryView(int maxIndex)
        {
            return new FunctionLibraryView(this, maxIndex);
        }

        private BoundFunctionEvaluation GetFunctionDefinition(string functionName, int maxIndex)
        {
            if (_functionDeclarationIndex.TryGetValue(functionName, out var functionDeclarationItem)
                && functionDeclarationItem.Index <= maxIndex)
            {
                //  TODO:  check if the function is already optimized
                var resolver = new FunctionEvaluationResolver();
                var simplifiedResolver = resolver.Resolve();

                return simplifiedResolver.FunctionEvaluation;

                return new BoundFunctionEvaluation(
                    functionDeclarationItem.FunctionSignature,
                    functionDeclarationItem.FunctionBody,
                    functionDeclarationItem.ParentFunctionLibrary);
            }
            if (_parentLibrary != null)
            {
                return _parentLibrary.GetFunctionDefinition(functionName);
            }
            else
            {
                throw new FunkException($"Can't find function definition for '{functionName}'");
            }
        }
    }
}