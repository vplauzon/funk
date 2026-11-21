using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace Funk.Runtime.Core
{
    internal record FunctionDeclaration(
        string Name,
        IImmutableList<FunctionParameterDeclaration> Parameters);
}