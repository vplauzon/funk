namespace Funk.Runtime.Functions
{
    public class RealFunctionEvaluation : PrimitiveFunctionEvaluationBase
    {
        private readonly double _value;

        public RealFunctionEvaluation(double value)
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