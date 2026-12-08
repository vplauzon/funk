using Funk.Parsing;
using Funk.Runtime.Core;

namespace Funk.Runtime
{
    public interface IFunctionLibrary
    {
        BoundFunctionEvaluation GetFunctionDefinition(string functionName);
    }
}