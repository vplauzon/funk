using System.Collections.Immutable;

namespace Funk.Runtime
{
    /// <summary>
    /// Map of function name to a stack of plan entry indexes.
    /// More than one significates the function name exists in multiple scopes.
    /// </summary>
    /// <param name="Map"></param>
    internal record VisibilityMap(IImmutableDictionary<string, IImmutableStack<int>> Map)
    {
        public static VisibilityMap EmptyMap { get; }
            = new(ImmutableDictionary<string, IImmutableStack<int>>.Empty);

        public VisibilityMap AddMapping(string name, int newEntryIndex)
        {
            if (Map.TryGetValue(name, out var stack))
            {
                return new(Map.SetItem(name, stack.Push(newEntryIndex)));
            }
            else
            {
                return new(Map.SetItem(name, ImmutableStack.Create(newEntryIndex)));
            }
        }

        /// <summary>
        /// Merge visibility maps with the last map taking precedence over the previous maps.
        /// </summary>
        /// <param name="visibilityMaps"></param>
        /// <returns></returns>
        public static VisibilityMap Merge(IEnumerable<VisibilityMap> visibilityMaps)
        {
            VisibilityMap MergeMaps(
                VisibilityMap previousMap,
                VisibilityMap incomingMap)
            {
                if (previousMap.Map.Count == 0)
                {
                    return incomingMap;
                }
                if (incomingMap.Map.Count == 0)
                {
                    return previousMap;
                }

                var map = previousMap.Map;

                foreach (var kvp in incomingMap.Map)
                {
                    if (map.TryGetValue(kvp.Key, out var stack))
                    {
                        // Incoming map takes precedence, so its stack must pop before the existing stack.
                        var mergedStack = stack;

                        foreach (var index in kvp.Value.Reverse())
                        {
                            mergedStack = mergedStack.Push(index);
                        }
                        map = map.SetItem(kvp.Key, mergedStack);
                    }
                    else
                    {
                        map = map.SetItem(kvp.Key, kvp.Value);
                    }
                }

                return new VisibilityMap(map);
            }

            ArgumentNullException.ThrowIfNull(visibilityMaps);

            var mergedMap = EmptyMap;

            foreach (var visibilityMap in visibilityMaps)
            {
                ArgumentNullException.ThrowIfNull(visibilityMap);
                mergedMap = MergeMaps(mergedMap, visibilityMap);
            }

            return mergedMap;
        }

        /// <summary>
        /// Merges the two maps:  <paramref name="visibilityMap"/> takes precedence over
        /// this map.
        /// </summary>
        /// <param name="visibilityMap"></param>
        /// <returns></returns>
        public VisibilityMap Merge(VisibilityMap visibilityMap)
        {
            ArgumentNullException.ThrowIfNull(visibilityMap);

            return Merge(new[] { this, visibilityMap });
        }

    }
}