using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JSONhelper
{
    public enum JqCommandShell
    {
        BashFile,
        WindowsCmdFile,
        PowerShellFile,
        BashInline,
        PowerShellInline,
        FilterOnly
    }

    public enum JqMultiSelectMode
    {
        Comma,
        Array,
        Object
    }

    public enum PathSegmentKind
    {
        Property,
        ArrayIndex,
        ArrayWildcard
    }

    public readonly record struct PathSegment(PathSegmentKind Kind, string? PropertyName, int? ArrayIndex)
    {
        public bool IsProperty => Kind == PathSegmentKind.Property;
        public bool IsArrayIndex => Kind == PathSegmentKind.ArrayIndex;
        public bool IsArrayWildcard => Kind == PathSegmentKind.ArrayWildcard;
        public bool IsArrayStep => Kind is PathSegmentKind.ArrayIndex or PathSegmentKind.ArrayWildcard;

        public static PathSegment Property(string name) => new(PathSegmentKind.Property, name, null);
        public static PathSegment Index(int index) => new(PathSegmentKind.ArrayIndex, null, index);
        public static PathSegment Wildcard() => new(PathSegmentKind.ArrayWildcard, null, null);
    }

    public sealed class JsonFieldInfo
    {
        public required IReadOnlyList<PathSegment> Segments { get; init; }
        public required string DisplayName { get; init; }
        public required string ValueSummary { get; init; }
        public required JsonValueKind ValueKind { get; init; }
        public required string ExactJqPath { get; init; }
        public required string WildcardJqPath { get; init; }

        /// <summary>
        /// True when this node represents an array container itself (not already ending in []).
        /// When iterateArrays is enabled, extracting this node unwraps its elements with [].
        /// </summary>
        public bool IsArrayContainer =>
            ValueKind == JsonValueKind.Array &&
            (Segments.Count == 0 || !Segments[^1].IsArrayWildcard);

        public IReadOnlyList<PathSegment> GetEffectiveSegments(bool iterateArrays)
        {
            if (iterateArrays && IsArrayContainer)
            {
                var list = new List<PathSegment>(Segments.Count + 1);
                list.AddRange(Segments);
                list.Add(PathSegment.Wildcard());
                return list;
            }

            return Segments;
        }

        public string GetPreferredKeyName()
        {
            for (int i = Segments.Count - 1; i >= 0; i--)
            {
                if (Segments[i].IsProperty)
                {
                    return Segments[i].PropertyName!;
                }
            }

            if (Segments.Count == 0)
            {
                return "root";
            }

            return Segments[^1].IsArrayIndex
                ? $"item_{Segments[^1].ArrayIndex}"
                : "items";
        }
    }

    public sealed record JqGenerationOptions(
        bool RawOutput,
        bool CompactOutput,
        bool IterateArrays,
        JqCommandShell Shell,
        JqMultiSelectMode MultiSelectMode,
        string InputFileName
    );

    public static partial class JqQueryBuilder
    {
        private static readonly JsonSerializerOptions RelaxedSerializerOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*$")]
        private static partial Regex SimpleIdentifierRegex();

        public static bool IsSimpleIdentifier(string name) =>
            !string.IsNullOrEmpty(name) && SimpleIdentifierRegex().IsMatch(name);

        public static string BuildPath(IReadOnlyList<PathSegment> segments, bool iterateArrays = false)
        {
            if (segments.Count == 0)
            {
                return ".";
            }

            var sb = new StringBuilder(".");
            for (int i = 0; i < segments.Count; i++)
            {
                var segment = segments[i];
                if (segment.IsProperty)
                {
                    string prop = segment.PropertyName!;
                    if (IsSimpleIdentifier(prop))
                    {
                        if (i > 0)
                        {
                            sb.Append('.');
                        }
                        sb.Append(prop);
                    }
                    else
                    {
                        sb.Append('[');
                        sb.Append(JsonSerializer.Serialize(prop, RelaxedSerializerOptions));
                        sb.Append(']');
                    }
                }
                else if (segment.IsArrayWildcard)
                {
                    sb.Append("[]");
                }
                else if (segment.IsArrayIndex)
                {
                    sb.Append(iterateArrays ? "[]" : $"[{segment.ArrayIndex!.Value}]");
                }
            }

            return sb.ToString();
        }

        public static string BuildFilter(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode)
        {
            if (selectedFields.Count == 0)
            {
                return ".";
            }

            // Deduplicate identical jq paths (e.g., when iterating arrays collapses [0].name and [1].name into [].name)
            var uniquePaths = new List<(string Path, JsonFieldInfo Field, IReadOnlyList<PathSegment> EffectiveSegments)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in selectedFields)
            {
                var effectiveSegments = field.GetEffectiveSegments(iterateArrays);
                string path = BuildPath(effectiveSegments, iterateArrays);
                if (seen.Add(path))
                {
                    uniquePaths.Add((path, field, effectiveSegments));
                }
            }

            if (uniquePaths.Count == 1)
            {
                return uniquePaths[0].Path;
            }

            if (TryFindCommonWildcardPrefixLength(
                    uniquePaths.Select(p => p.EffectiveSegments).ToList(),
                    iterateArrays,
                    out int prefixLen))
            {
                var prefixSegments = uniquePaths[0].EffectiveSegments.Take(prefixLen).ToList();
                string prefixPath = BuildPath(prefixSegments, iterateArrays);

                var relativeItems = uniquePaths.Select(item =>
                {
                    var relSegments = item.EffectiveSegments.Skip(prefixLen).ToList();
                    string relPath = BuildPath(relSegments, iterateArrays);
                    return (Path: relPath, item.Field);
                }).ToList();

                string body = multiSelectMode switch
                {
                    JqMultiSelectMode.Array => "[" + string.Join(", ", relativeItems.Select(p => p.Path)) + "]",
                    JqMultiSelectMode.Object => BuildObjectFilter(relativeItems),
                    _ => string.Join(", ", relativeItems.Select(p => p.Path))
                };

                return $"{prefixPath} | {body}";
            }

            var flatItems = uniquePaths.Select(p => (p.Path, p.Field)).ToList();
            return multiSelectMode switch
            {
                JqMultiSelectMode.Array => "[" + string.Join(", ", flatItems.Select(p => p.Path)) + "]",
                JqMultiSelectMode.Object => BuildObjectFilter(flatItems),
                _ => string.Join(", ", flatItems.Select(p => p.Path))
            };
        }

        private static bool TryFindCommonWildcardPrefixLength(
            IReadOnlyList<IReadOnlyList<PathSegment>> segmentLists,
            bool iterateArrays,
            out int prefixLength)
        {
            prefixLength = 0;
            if (segmentLists.Count < 2)
            {
                return false;
            }

            int minLen = segmentLists.Min(s => s.Count);
            int lastWildcardArrayMatch = -1;

            for (int i = 0; i < minLen; i++)
            {
                var first = segmentLists[0][i];
                bool allMatch = true;
                bool isWildcardArrayStep = false;

                for (int f = 1; f < segmentLists.Count; f++)
                {
                    var current = segmentLists[f][i];
                    if (first.IsProperty && current.IsProperty)
                    {
                        if (!string.Equals(first.PropertyName, current.PropertyName, StringComparison.Ordinal))
                        {
                            allMatch = false;
                            break;
                        }
                    }
                    else if (first.IsArrayStep && current.IsArrayStep)
                    {
                        bool firstIsWild = first.IsArrayWildcard || iterateArrays;
                        bool currentIsWild = current.IsArrayWildcard || iterateArrays;

                        if (firstIsWild && currentIsWild)
                        {
                            isWildcardArrayStep = true;
                        }
                        else if (!firstIsWild && !currentIsWild && first.ArrayIndex == current.ArrayIndex)
                        {
                            // Same concrete index; keep checking further segments for a later wildcard
                        }
                        else
                        {
                            allMatch = false;
                            break;
                        }
                    }
                    else
                    {
                        allMatch = false;
                        break;
                    }
                }

                if (!allMatch)
                {
                    break;
                }

                if (isWildcardArrayStep)
                {
                    lastWildcardArrayMatch = i;
                }
            }

            if (lastWildcardArrayMatch >= 0)
            {
                prefixLength = lastWildcardArrayMatch + 1;
                return true;
            }

            return false;
        }

        private static string BuildObjectFilter(IReadOnlyList<(string Path, JsonFieldInfo Field)> items)
        {
            var usedKeys = new Dictionary<string, int>(StringComparer.Ordinal);
            var parts = new List<string>(items.Count);

            foreach (var (path, field) in items)
            {
                string baseKey = field.GetPreferredKeyName();
                string key = baseKey;
                if (usedKeys.TryGetValue(baseKey, out int count))
                {
                    count++;
                    usedKeys[baseKey] = count;
                    key = $"{baseKey}_{count}";
                }
                else
                {
                    usedKeys[baseKey] = 1;
                }

                string formattedKey = IsSimpleIdentifier(key)
                    ? key
                    : JsonSerializer.Serialize(key, RelaxedSerializerOptions);

                parts.Add($"{formattedKey}: {path}");
            }

            return "{" + string.Join(", ", parts) + "}";
        }

        public static string BuildCommand(
            string filter,
            string? rawJson,
            JqGenerationOptions options)
        {
            if (options.Shell == JqCommandShell.FilterOnly)
            {
                return filter;
            }

            var flags = new List<string>();
            if (options.RawOutput)
            {
                flags.Add("-r");
            }
            if (options.CompactOutput)
            {
                flags.Add("-c");
            }

            string flagPart = flags.Count > 0 ? " " + string.Join(" ", flags) : string.Empty;
            string fileName = string.IsNullOrWhiteSpace(options.InputFileName)
                ? "data.json"
                : options.InputFileName.Trim();

            return options.Shell switch
            {
                JqCommandShell.BashFile =>
                    $"jq{flagPart} {EscapeBashSingleQuoted(filter)} {EscapeBashFileArg(fileName)}",

                JqCommandShell.WindowsCmdFile =>
                    $"jq{flagPart} {EscapeCmdDoubleQuoted(filter)} {EscapeCmdFileArg(fileName)}",

                JqCommandShell.PowerShellFile =>
                    $"jq{flagPart} {EscapePowerShellSingleQuoted(filter)} {EscapePowerShellFileArg(fileName)}",

                JqCommandShell.BashInline =>
                    $"printf '%s\\n' {EscapeBashSingleQuoted(MinifyJson(rawJson))} | jq{flagPart} {EscapeBashSingleQuoted(filter)}",

                JqCommandShell.PowerShellInline =>
                    $"{EscapePowerShellSingleQuoted(MinifyJson(rawJson))} | jq{flagPart} {EscapePowerShellSingleQuoted(filter)}",

                _ => filter
            };
        }

        public static string EvaluatePreview(
            JsonElement root,
            IReadOnlyList<JsonFieldInfo> selectedFields,
            JqGenerationOptions options)
        {
            if (selectedFields.Count == 0)
            {
                return FormatJsonElement(root, options.RawOutput, options.CompactOutput);
            }

            // Deduplicate by effective path just like BuildFilter
            var effectiveEntries = new List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in selectedFields)
            {
                var effSegs = field.GetEffectiveSegments(options.IterateArrays);
                string path = BuildPath(effSegs, options.IterateArrays);
                if (seen.Add(path))
                {
                    effectiveEntries.Add((field, effSegs));
                }
            }

            if (effectiveEntries.Count == 1)
            {
                var results = ExtractValues(root, effectiveEntries[0].Segments, options.IterateArrays);
                const int maxValues = 500;
                var lines = new List<string>(Math.Min(results.Count, maxValues + 1));
                for (int i = 0; i < results.Count; i++)
                {
                    if (i >= maxValues)
                    {
                        lines.Add($"... ({results.Count - maxValues} more values truncated in preview)");
                        break;
                    }
                    lines.Add(FormatJsonElement(results[i], options.RawOutput, options.CompactOutput));
                }
                return string.Join(Environment.NewLine, lines);
            }

            if (TryFindCommonWildcardPrefixLength(
                    effectiveEntries.Select(e => e.Segments).ToList(),
                    options.IterateArrays,
                    out int prefixLen))
            {
                var prefixSegments = effectiveEntries[0].Segments.Take(prefixLen).ToList();
                var pipedRoots = ExtractValues(root, prefixSegments, options.IterateArrays);

                var relativeEntries = effectiveEntries.Select(e =>
                    (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList();

                var perItemOutputs = new List<string>();
                const int maxItems = 200;
                for (int i = 0; i < pipedRoots.Count; i++)
                {
                    if (i >= maxItems)
                    {
                        perItemOutputs.Add($"... ({pipedRoots.Count - maxItems} more items truncated in preview)");
                        break;
                    }
                    perItemOutputs.Add(EvaluateMultiFieldOnRoot(pipedRoots[i], relativeEntries, options));
                }

                return string.Join(Environment.NewLine, perItemOutputs);
            }

            return EvaluateMultiFieldOnRoot(root, effectiveEntries, options);
        }

        private static string EvaluateMultiFieldOnRoot(
            JsonElement root,
            IReadOnlyList<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> effectiveEntries,
            JqGenerationOptions options)
        {
            if (options.MultiSelectMode == JqMultiSelectMode.Comma)
            {
                var allLines = new List<string>();
                const int maxLines = 500;
                foreach (var (_, segments) in effectiveEntries)
                {
                    var values = ExtractValues(root, segments, options.IterateArrays);
                    foreach (var val in values)
                    {
                        if (allLines.Count >= maxLines)
                        {
                            allLines.Add($"... (preview truncated at {maxLines} lines)");
                            return string.Join(Environment.NewLine, allLines);
                        }
                        allLines.Add(FormatJsonElement(val, options.RawOutput, options.CompactOutput));
                    }
                }
                return string.Join(Environment.NewLine, allLines);
            }

            if (options.MultiSelectMode == JqMultiSelectMode.Array)
            {
                using var ms = new MemoryStream();
                using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = !options.CompactOutput, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
                {
                    writer.WriteStartArray();
                    foreach (var (_, segments) in effectiveEntries)
                    {
                        foreach (var val in ExtractValues(root, segments, options.IterateArrays))
                        {
                            val.WriteTo(writer);
                        }
                    }
                    writer.WriteEndArray();
                }
                return Encoding.UTF8.GetString(ms.ToArray());
            }

            // Object mode: matches jq's Cartesian expansion when array iteration yields multiple values per key
            var keySeries = new List<(string Key, List<JsonElement> Values)>();
            var usedKeys = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var (field, segments) in effectiveEntries)
            {
                string baseKey = field.GetPreferredKeyName();
                string key = baseKey;
                if (usedKeys.TryGetValue(baseKey, out int count))
                {
                    count++;
                    usedKeys[baseKey] = count;
                    key = $"{baseKey}_{count}";
                }
                else
                {
                    usedKeys[baseKey] = 1;
                }

                keySeries.Add((key, ExtractValues(root, segments, options.IterateArrays)));
            }

            var renderedObjects = new List<string>();
            const int maxPreviewObjects = 200;
            BuildObjectCombinations(keySeries, 0, new List<(string Key, JsonElement Value)>(keySeries.Count), renderedObjects, options.CompactOutput, maxPreviewObjects);

            if (renderedObjects.Count >= maxPreviewObjects)
            {
                renderedObjects.Add($"... (preview truncated at {maxPreviewObjects} objects)");
            }

            return string.Join(Environment.NewLine, renderedObjects);
        }

        private static void BuildObjectCombinations(
            List<(string Key, List<JsonElement> Values)> series,
            int index,
            List<(string Key, JsonElement Value)> current,
            List<string> output,
            bool compact,
            int maxCount)
        {
            if (output.Count >= maxCount)
            {
                return;
            }

            if (index == series.Count)
            {
                using var ms = new MemoryStream();
                using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = !compact, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
                {
                    writer.WriteStartObject();
                    foreach (var (k, v) in current)
                    {
                        writer.WritePropertyName(k);
                        v.WriteTo(writer);
                    }
                    writer.WriteEndObject();
                }
                output.Add(Encoding.UTF8.GetString(ms.ToArray()));
                return;
            }

            var (key, values) = series[index];
            foreach (var val in values)
            {
                current.Add((key, val));
                BuildObjectCombinations(series, index + 1, current, output, compact, maxCount);
                current.RemoveAt(current.Count - 1);
                if (output.Count >= maxCount)
                {
                    return;
                }
            }
        }

        public static List<JsonElement> ExtractValues(
            JsonElement root,
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays)
        {
            var current = new List<JsonElement> { root };

            foreach (var segment in segments)
            {
                var next = new List<JsonElement>();
                foreach (var element in current)
                {
                    if (segment.IsProperty)
                    {
                        if (element.ValueKind == JsonValueKind.Object &&
                            element.TryGetProperty(segment.PropertyName!, out var propValue))
                        {
                            next.Add(propValue);
                        }
                        else if (element.ValueKind == JsonValueKind.Object)
                        {
                            // jq returns null when a property does not exist on an object
                            using var nullDoc = JsonDocument.Parse("null");
                            next.Add(nullDoc.RootElement.Clone());
                        }
                    }
                    else if (segment.IsArrayWildcard)
                    {
                        if (element.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in element.EnumerateArray())
                            {
                                next.Add(item);
                            }
                        }
                    }
                    else if (segment.IsArrayIndex)
                    {
                        if (element.ValueKind == JsonValueKind.Array)
                        {
                            if (iterateArrays)
                            {
                                foreach (var item in element.EnumerateArray())
                                {
                                    next.Add(item);
                                }
                            }
                            else
                            {
                                int idx = segment.ArrayIndex!.Value;
                                int len = element.GetArrayLength();
                                if (idx >= 0 && idx < len)
                                {
                                    next.Add(element[idx]);
                                }
                            }
                        }
                    }
                }
                current = next;
                if (current.Count == 0)
                {
                    break;
                }
            }

            return current;
        }

        public static string FormatJsonElement(JsonElement element, bool rawOutput, bool compactOutput)
        {
            if (rawOutput && element.ValueKind == JsonValueKind.String)
            {
                return element.GetString() ?? string.Empty;
            }

            if (compactOutput)
            {
                return element.GetRawText();
            }

            using var ms = new MemoryStream();
            using (var writer = new Utf8JsonWriter(ms, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                element.WriteTo(writer);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static string MinifyJson(string? rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                return "{}";
            }

            try
            {
                using var doc = JsonDocument.Parse(rawJson);
                return JsonSerializer.Serialize(doc.RootElement, RelaxedSerializerOptions);
            }
            catch
            {
                return rawJson.Trim();
            }
        }

        public static string EscapeBashSingleQuoted(string value)
        {
            return "'" + value.Replace("'", "'\\''") + "'";
        }

        public static string EscapeBashFileArg(string fileName)
        {
            if (Regex.IsMatch(fileName, @"^[A-Za-z0-9_./\\:-]+$"))
            {
                return fileName;
            }
            return EscapeBashSingleQuoted(fileName);
        }

        public static string EscapePowerShellSingleQuoted(string value)
        {
            return "'" + value.Replace("'", "''") + "'";
        }

        public static string EscapePowerShellFileArg(string fileName)
        {
            if (Regex.IsMatch(fileName, @"^[A-Za-z0-9_./\\:-]+$"))
            {
                return fileName;
            }
            return EscapePowerShellSingleQuoted(fileName);
        }

        public static string EscapeCmdDoubleQuoted(string value)
        {
            // Escape embedded double quotes for Windows command-line parsing (jq / MSVCRT)
            var sb = new StringBuilder("\"");
            int backslashCount = 0;

            foreach (char c in value)
            {
                if (c == '\\')
                {
                    backslashCount++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashCount * 2 + 1);
                    sb.Append('"');
                    backslashCount = 0;
                }
                else
                {
                    if (backslashCount > 0)
                    {
                        sb.Append('\\', backslashCount);
                        backslashCount = 0;
                    }
                    sb.Append(c);
                }
            }

            if (backslashCount > 0)
            {
                sb.Append('\\', backslashCount * 2);
            }

            sb.Append('"');
            return sb.ToString();
        }

        public static string EscapeCmdFileArg(string fileName)
        {
            if (Regex.IsMatch(fileName, @"^[A-Za-z0-9_./\\:-]+$"))
            {
                return fileName;
            }
            return EscapeCmdDoubleQuoted(fileName);
        }
    }
}
