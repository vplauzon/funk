using System.Collections.Immutable;

namespace Funk.Runtime
{
    public class NativeModuleProvider
    {
        #region Constructor
        private NativeModuleProvider()
        {
            var nativeModuleMap = new Dictionary<string, string>();
            var nativeModuleNames = new string[]
            {
                "sys",
                "sys.arithmetic",
                "sys.logic",
                "sys.collections"
            };

            foreach (var name in nativeModuleNames)
            {
                nativeModuleMap.Add(name, GetModuleContent(name));
            }

            NativeModuleNames = nativeModuleNames;
            NativeModuleMap = nativeModuleMap.ToImmutableDictionary();
        }
        #endregion

        public static NativeModuleProvider Instance { get; } = new NativeModuleProvider();

        /// <summary>In order to import, i.e. nth includes (n-1)th.</summary>>
        public IEnumerable<string> NativeModuleNames { get; }

        public IReadOnlyDictionary<string, string> NativeModuleMap { get; }

        private static string GetModuleContent(string moduleName)
        {
            var resourceName = $"{typeof(NativeModuleProvider).Namespace}.Modules.{moduleName}.txt";
            using var stream = typeof(NativeModuleProvider).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Can't find resource file '{resourceName}'");
            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }
    }
}
