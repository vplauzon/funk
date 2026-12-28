using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace Funk.Runtime.Functions
{
    internal record FunctionSignature(
        string Name,
        IImmutableList<FunctionParameterDeclaration> Parameters);
}