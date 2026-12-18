using Funk.Parsing;
using System;
using System.Collections.Generic;
using System.Text;

namespace Funk.Runtime.Core
{
    public class AstFunctionEvaluation : FunctionEvaluationBase
    {
        public AstFunctionEvaluation(
            IReadOnlyList<ImportStatementNode> importStatements,
            IReadOnlyList<FunctionDeclarationNode> functionDeclarations,
            FunctionEvaluationNode functionEvaluation)
        {
            ImportStatements = importStatements;
            FunctionDeclarations = functionDeclarations;
            FunctionEvaluation = functionEvaluation;
        }

        public override FunctionLevel FunctionLevel => FunctionLevel.AbstractSyntaxTree;

        public IReadOnlyList<ImportStatementNode> ImportStatements { get; }

        public IReadOnlyList<FunctionDeclarationNode> FunctionDeclarations { get; }

        public FunctionEvaluationNode FunctionEvaluation { get; }

        public override T Visit<T>(
            Func<PrimitiveFunctionEvaluation, T> primitiveVisitor,
            Func<AstFunctionEvaluation, T> astVisitor,
            Func<UnboundFunctionEvaluation, T> unboundVisitor,
            Func<BoundFunctionEvaluation, T> boundFunctionVisitor,
            Func<BoundParameterEvaluation, T> boundParameterVisitor)
        {
            return astVisitor(this);
        }

        public override string ToScriptText()
        {
            return "<Abstract Syntax Tree>";
        }
    }
}