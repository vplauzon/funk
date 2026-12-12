using Funk.Parsing;
using Funk.Runtime.Core;

namespace Funk.Runtime
{
    /// <summary>
    /// Holds different caches so should be used as a singleton but isn't thread safe.
    /// </summary>
    public class FunkRuntime
    {
        private readonly NativeModuleProvider _nativeModuleProvider = new();

        public async Task<FunctionEvaluationBase?> RunScriptAsync(string scriptText)
        {
            var script = ScriptParser.ParseAdHocScript(scriptText);

            if (script.FunctionEvaluation != null)
            {
                var executionPlan = new DynamicExecutionPlan(
                    _nativeModuleProvider.NativeModules,
                    script);
                var evaluation = executionPlan.Evaluate(0);

                return evaluation;
            }
            else
            {   //  There are no function evaluation in the script
                return null;
            }
        }
    }
}