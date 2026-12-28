using Funk.Runtime.Types;
using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Functions
{
    internal record FunctionParameterDeclaration(string Name, FunkTypeBase? FunkType);
}