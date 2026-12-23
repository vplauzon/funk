namespace Funk.Runtime.Functions
{
    public class StringFunctionEvaluation : PrimitiveFunctionEvaluationBase
    {
        private readonly string _value;

        public StringFunctionEvaluation(string value)
        {
            _value = value ?? throw new ArgumentNullException(nameof(value));
        }

        public override object Value => _value;

        public override string ToScriptText()
        {
            return $"\"{_value}\"";
        }
    }
}