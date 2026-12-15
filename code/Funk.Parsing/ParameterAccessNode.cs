using System.Linq.Expressions;

namespace Funk.Parsing
{
    public record ParameterAccessNode(FunctionEvaluationNode Expression, IReadOnlyList<string> Names);
}