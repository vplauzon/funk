using Funk.Parsing;
using Funk.Runtime.Core;

namespace Funk.Runtime
{
    internal class FunctionEvaluationResolver
    {
        private readonly IFunctionLibrary _parentLibrary;

        #region Constructors
        public FunctionEvaluationResolver(
            FunctionEvaluationNode functionEvaluationNode,
            IFunctionLibrary parentLibrary)
            : this(new NodeFunctionEvaluation(functionEvaluationNode), parentLibrary)
        {
        }

        public FunctionEvaluationResolver(
            FunctionEvaluationBase functionEvaluation,
            IFunctionLibrary parentLibrary)
        {
            FunctionEvaluation = functionEvaluation;
            _parentLibrary = parentLibrary;
        }
        #endregion

        public FunctionEvaluationBase FunctionEvaluation { get; }

        public FunctionEvaluationResolver Resolve()
        {
            var resolvedEvaluation = FunctionEvaluation.Visit(
                //  A primitive remains a primitive
                p => p,
                //  We "compile" the first layer of an evaluation
                n => CoreRepresentationFactory.Create(n.FunctionEvaluationNode),
                //  Bind function
                u => ResolveUnboundFunction(u),
                //  Evaluate bound functions
                b => EvaluateBoundFunction(b));

            return new FunctionEvaluationResolver(
                resolvedEvaluation ?? FunctionEvaluation,
                _parentLibrary);
        }

        private FunctionEvaluationBase? ResolveUnboundFunction(UnboundFunctionEvaluation evaluation)
        {
            var functionDefinition =
                _parentLibrary.GetFunctionDefinition(evaluation.FunctionName);

            return new BoundFunctionEvaluation(functionDefinition);
        }


        private FunctionEvaluationBase? EvaluateBoundFunction(BoundFunctionEvaluation boundFunction)
        {
            return boundFunction.FunctionDefinition.Evaluate();
        }
    }
}