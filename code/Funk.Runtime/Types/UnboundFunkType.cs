using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Types
{
    internal class UnboundFunkType : FunkTypeBase
    {
        public UnboundFunkType(string typeName)
        {
            TypeName = typeName;
        }

        public string TypeName { get; }
    }
}