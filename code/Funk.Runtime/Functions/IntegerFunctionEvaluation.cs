namespace Funk.Runtime.Functions
{
    public class IntegerFunctionEvaluation : PrimitiveFunctionEvaluationBase
    {
        private readonly long _value;

        public IntegerFunctionEvaluation(long value)
        {
            _value = value;
        }

        public override object Value => _value;

        public override string ToScriptText()
        {
            return _value.ToString();
        }
    }
}