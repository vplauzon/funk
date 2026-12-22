using Funk.Parsing;
using Funk.Runtime.Functions;

namespace Funk.Runtime
{
    /// <summary>
    /// Holds different caches so should be used as a singleton but isn't thread safe.
    /// </summary>
    public class FunkRuntime
    {
        public async Task<FunctionEvaluationBase?> RunScriptAsync(string scriptText)
        {
            var script = ScriptParser.ParseAdHocScript(scriptText);

            if (script.FunctionEvaluation != null)
            {
                var nativeModuleProvider = NativeModuleProvider.Instance;
                var moduleMap = nativeModuleProvider.NativeModuleMap
                    .Select(p => KeyValuePair.Create(p.Key, ScriptParser.ParseModule(p.Value)))
                    .ToDictionary();
                var executionPlan = new DynamicExecutionPlan(
                    nativeModuleProvider.NativeModuleNames,
                    moduleMap,
                    script);
                var evaluation = executionPlan.Evaluate();

                return evaluation;
            }
            else
            {   //  There are no function evaluation in the script
                return null;
            }
        }
    }
}