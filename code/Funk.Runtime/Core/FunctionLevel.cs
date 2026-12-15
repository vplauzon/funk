using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Core
{
    public enum FunctionLevel
    {
        Primitive,
        Symbolic,
        Evaluation,
        AmbiantParameter,
        ExplicitParameter,
        UnboundFunction,
        AbstractSyntaxTree
    }
}