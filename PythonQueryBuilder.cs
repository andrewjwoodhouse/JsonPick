using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace JSONhelper
{
    public enum PythonOutputFormat
    {
        ScriptFromFile,
        ScriptInlineJson,
        OneLinerFile,
        ExpressionOnly
    }

    public sealed record PythonGenerationOptions(
        bool SafeAccess,
        bool IterateArrays,
        PythonOutputFormat Format,
        JqMultiSelectMode MultiSelectMode,
        string InputFileName
    );

    public static class PythonQueryBuilder
    {
        private static readonly JsonSerializerOptions PrettyJsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static readonly HashSet<string> ReservedPythonNames = new(StringComparer.Ordinal)
        {
            "False", "None", "True", "and", "as", "assert", "async", "await",
            "break", "class", "continue", "def", "del", "elif", "else", "except",
            "finally", "for", "from", "global", "if", "import", "in", "is",
            "lambda", "nonlocal", "not", "or", "pass", "raise", "return", "try",
            "while", "with", "yield", "match", "case",
            "data", "json", "f", "value", "values", "result", "raw_json"
        };

        public static string BuildExpression(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            bool useSingleQuotes = false)
        {
            var uniqueEntries = DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (uniqueEntries.Count == 0)
            {
                return "data";
            }

            if (uniqueEntries.Count == 1)
            {
                return BuildSingleExpression(
                    rootVar: "data",
                    segments: uniqueEntries[0].Segments,
                    safeAccess: safeAccess,
                    iterateArrays: iterateArrays,
                    useSingleQuotes: useSingleQuotes,
                    usedVars: new HashSet<string>(ReservedPythonNames, StringComparer.Ordinal));
            }

            if (TryFindCommonWildcardPrefixLength(
                    uniqueEntries.Select(e => e.Segments).ToList(),
                    iterateArrays,
                    out int prefixLen))
            {
                return BuildSharedPrefixMultiExpression(
                    uniqueEntries,
                    prefixLen,
                    safeAccess,
                    iterateArrays,
                    multiSelectMode,
                    useSingleQuotes);
            }

            return BuildMultiValueBody(
                rootVar: "data",
                items: uniqueEntries.Select(e => (e.Field, e.Segments)).ToList(),
                safeAccess: safeAccess,
                iterateArrays: iterateArrays,
                multiSelectMode: multiSelectMode,
                useSingleQuotes: useSingleQuotes,
                usedVars: new HashSet<string>(ReservedPythonNames, StringComparer.Ordinal));
        }

        public static string BuildCode(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            string? rawJson,
            PythonGenerationOptions options)
        {
            string fileName = string.IsNullOrWhiteSpace(options.InputFileName)
                ? "data.json"
                : options.InputFileName.Trim();

            if (options.Format == PythonOutputFormat.ExpressionOnly)
            {
                return BuildExpression(
                    selectedFields,
                    options.SafeAccess,
                    options.IterateArrays,
                    options.MultiSelectMode,
                    useSingleQuotes: false);
            }

            bool isMultiItemResult = IsStreamOrListExtraction(selectedFields, options.IterateArrays);

            if (options.Format == PythonOutputFormat.OneLinerFile)
            {
                string expr = BuildExpression(
                    selectedFields,
                    options.SafeAccess,
                    options.IterateArrays,
                    options.MultiSelectMode,
                    useSingleQuotes: true);

                string fileLiteral = ToPythonStringLiteral(fileName, useSingleQuotes: true);
                string printStmt = isMultiItemResult
                    ? $"print('\\n'.join(map(str, {expr})))"
                    : $"print({expr})";

                string pythonCmd = $"import json; data = json.load(open({fileLiteral}, encoding='utf-8')); {printStmt}";
                return $"python -c {JqQueryBuilder.EscapeCmdDoubleQuoted(pythonCmd)}";
            }

            string expression = BuildExpression(
                selectedFields,
                options.SafeAccess,
                options.IterateArrays,
                options.MultiSelectMode,
                useSingleQuotes: false);

            var sb = new StringBuilder();
            sb.AppendLine("import json");
            sb.AppendLine();

            if (options.Format == PythonOutputFormat.ScriptFromFile)
            {
                string fileLiteral = ToPythonStringLiteral(fileName, useSingleQuotes: false);
                sb.AppendLine($"with open({fileLiteral}, \"r\", encoding=\"utf-8\") as f:");
                sb.AppendLine("    data = json.load(f)");
            }
            else // ScriptInlineJson
            {
                string pretty = FormatJsonOrFallback(rawJson);
                if (!pretty.Contains("'''", StringComparison.Ordinal) && !pretty.EndsWith('\''))
                {
                    sb.AppendLine("raw_json = r'''");
                    sb.AppendLine(pretty);
                    sb.AppendLine("'''");
                    sb.AppendLine("data = json.loads(raw_json)");
                }
                else
                {
                    string compact = JqQueryBuilder.MinifyJson(rawJson);
                    sb.AppendLine($"data = json.loads({ToPythonStringLiteral(compact, useSingleQuotes: false)})");
                }
            }

            sb.AppendLine();
            if (isMultiItemResult)
            {
                sb.AppendLine($"values = {expression}");
                sb.AppendLine("for value in values:");
                sb.Append("    print(value)");
            }
            else
            {
                sb.AppendLine($"value = {expression}");
                sb.Append("print(value)");
            }

            return sb.ToString();
        }

        private static bool IsStreamOrListExtraction(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays)
        {
            var uniqueEntries = DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (uniqueEntries.Count == 0)
            {
                return false;
            }

            if (uniqueEntries.Count == 1)
            {
                return uniqueEntries[0].Segments.Any(s => s.IsArrayWildcard || (iterateArrays && s.IsArrayIndex));
            }

            return TryFindCommonWildcardPrefixLength(
                uniqueEntries.Select(e => e.Segments).ToList(),
                iterateArrays,
                out _);
        }

        private static List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> DeduplicateEffectiveFields(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays)
        {
            var result = new List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (var field in selectedFields)
            {
                var effSegs = field.GetEffectiveSegments(iterateArrays);
                string key = JqQueryBuilder.BuildPath(effSegs, iterateArrays);
                if (seen.Add(key))
                {
                    result.Add((field, effSegs));
                }
            }

            return result;
        }

        private static string BuildSingleExpression(
            string rootVar,
            IReadOnlyList<PathSegment> segments,
            bool safeAccess,
            bool iterateArrays,
            bool useSingleQuotes,
            HashSet<string> usedVars)
        {
            if (segments.Count == 0)
            {
                return rootVar;
            }

            // Split segments by wildcard array steps:
            //   chunks[0] -> array0 -> chunks[1] -> array1 -> ... -> chunks[k]
            var chunks = new List<List<PathSegment>>();
            var current = new List<PathSegment>();
            foreach (var seg in segments)
            {
                if (seg.IsArrayWildcard || (iterateArrays && seg.IsArrayIndex))
                {
                    chunks.Add(current);
                    current = [];
                }
                else
                {
                    current.Add(seg);
                }
            }
            chunks.Add(current);

            int wildcardCount = chunks.Count - 1;
            if (wildcardCount == 0)
            {
                return BuildDirectAccess(rootVar, chunks[0], safeAccess, defaultIfMissing: null, useSingleQuotes);
            }

            // Special case: single trailing wildcard (e.g. .name[] or .[]) -> the list itself!
            if (wildcardCount == 1 && chunks[1].Count == 0)
            {
                return BuildDirectAccess(
                    rootVar,
                    chunks[0],
                    safeAccess,
                    defaultIfMissing: "[]",
                    useSingleQuotes);
            }

            // Build comprehension clauses for each wildcard step
            var clauses = new List<string>(wildcardCount);
            string currentVar = rootVar;

            for (int w = 0; w < wildcardCount; w++)
            {
                string iterableExpr = BuildDirectAccess(
                    currentVar,
                    chunks[w],
                    safeAccess,
                    defaultIfMissing: "[]",
                    useSingleQuotes);

                string hintName = FindLastPropertyName(chunks[w]) ?? "item";
                string loopVar = AllocateLoopVariable(hintName, usedVars);
                clauses.Add($"for {loopVar} in {iterableExpr}");
                currentVar = loopVar;
            }

            string finalExpr = BuildDirectAccess(
                currentVar,
                chunks[^1],
                safeAccess,
                defaultIfMissing: null,
                useSingleQuotes);

            return $"[{finalExpr} {string.Join(" ", clauses)}]";
        }

        private static string BuildSharedPrefixMultiExpression(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            int prefixLen,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            bool useSingleQuotes)
        {
            var usedVars = new HashSet<string>(ReservedPythonNames, StringComparer.Ordinal);
            var prefixSegments = entries[0].Segments.Take(prefixLen).ToList();

            // Split prefix into comprehension clauses (prefix always ends with a wildcard array step)
            var chunks = new List<List<PathSegment>>();
            var current = new List<PathSegment>();
            foreach (var seg in prefixSegments)
            {
                if (seg.IsArrayWildcard || (iterateArrays && seg.IsArrayIndex))
                {
                    chunks.Add(current);
                    current = [];
                }
                else
                {
                    current.Add(seg);
                }
            }

            var clauses = new List<string>(chunks.Count);
            string currentVar = "data";
            foreach (var chunk in chunks)
            {
                string iterableExpr = BuildDirectAccess(
                    currentVar,
                    chunk,
                    safeAccess,
                    defaultIfMissing: "[]",
                    useSingleQuotes);

                string hintName = FindLastPropertyName(chunk) ?? "item";
                string loopVar = AllocateLoopVariable(hintName, usedVars);
                clauses.Add($"for {loopVar} in {iterableExpr}");
                currentVar = loopVar;
            }

            var relativeItems = entries.Select(e =>
                (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList();

            string body = BuildMultiValueBody(
                currentVar,
                relativeItems,
                safeAccess,
                iterateArrays,
                multiSelectMode,
                useSingleQuotes,
                usedVars);

            return $"[{body} {string.Join(" ", clauses)}]";
        }

        private static string BuildMultiValueBody(
            string rootVar,
            IReadOnlyList<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> items,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            bool useSingleQuotes,
            HashSet<string> usedVars)
        {
            if (multiSelectMode == JqMultiSelectMode.Object)
            {
                var usedKeys = new Dictionary<string, int>(StringComparer.Ordinal);
                var pairs = new List<string>(items.Count);

                foreach (var (field, segs) in items)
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

                    string valExpr = BuildSingleExpression(
                        rootVar,
                        segs,
                        safeAccess,
                        iterateArrays,
                        useSingleQuotes,
                        new HashSet<string>(usedVars, StringComparer.Ordinal));

                    pairs.Add($"{ToPythonStringLiteral(key, useSingleQuotes)}: {valExpr}");
                }

                return "{" + string.Join(", ", pairs) + "}";
            }

            var expressions = items.Select(item => BuildSingleExpression(
                rootVar,
                item.Segments,
                safeAccess,
                iterateArrays,
                useSingleQuotes,
                new HashSet<string>(usedVars, StringComparer.Ordinal))).ToList();

            return multiSelectMode == JqMultiSelectMode.Array
                ? "[" + string.Join(", ", expressions) + "]"
                : "(" + string.Join(", ", expressions) + ")";
        }

        private static string BuildDirectAccess(
            string baseExpr,
            IReadOnlyList<PathSegment> segments,
            bool safeAccess,
            string? defaultIfMissing,
            bool useSingleQuotes)
        {
            if (segments.Count == 0)
            {
                return baseExpr;
            }

            string expr = baseExpr;
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                bool isLast = i == segments.Count - 1;

                if (seg.IsProperty)
                {
                    string keyLit = ToPythonStringLiteral(seg.PropertyName!, useSingleQuotes);
                    if (safeAccess)
                    {
                        if (isLast)
                        {
                            expr = defaultIfMissing is not null
                                ? $"{expr}.get({keyLit}, {defaultIfMissing})"
                                : $"{expr}.get({keyLit})";
                        }
                        else
                        {
                            string nextFallback = segments[i + 1].IsArrayIndex ? "[]" : "{}";
                            expr = $"{expr}.get({keyLit}, {nextFallback})";
                        }
                    }
                    else
                    {
                        expr = $"{expr}[{keyLit}]";
                    }
                }
                else if (seg.IsArrayIndex)
                {
                    int idx = seg.ArrayIndex!.Value;
                    if (safeAccess)
                    {
                        string fallback = isLast ? (defaultIfMissing ?? "None") : (segments[i + 1].IsArrayIndex ? "[]" : "{}");
                        expr = $"({expr}[{idx}] if len({expr}) > {idx} else {fallback})";
                    }
                    else
                    {
                        expr = $"{expr}[{idx}]";
                    }
                }
            }

            return expr;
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
                            // Same concrete index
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

        private static string? FindLastPropertyName(IReadOnlyList<PathSegment> segments)
        {
            for (int i = segments.Count - 1; i >= 0; i--)
            {
                if (segments[i].IsProperty)
                {
                    return segments[i].PropertyName;
                }
            }
            return null;
        }

        private static string AllocateLoopVariable(string rawHint, HashSet<string> usedVars)
        {
            string candidate = Singularize(SanitizeIdentifier(rawHint));
            if (string.IsNullOrEmpty(candidate) || ReservedPythonNames.Contains(candidate))
            {
                candidate = "item";
            }

            string finalName = candidate;
            int suffix = 2;
            while (!usedVars.Add(finalName))
            {
                finalName = $"{candidate}_{suffix++}";
            }

            return finalName;
        }

        private static string SanitizeIdentifier(string name)
        {
            var sb = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == '_')
                {
                    sb.Append(char.ToLowerInvariant(c));
                }
                else if (sb.Length > 0 && sb[^1] != '_')
                {
                    sb.Append('_');
                }
            }

            string result = sb.ToString().Trim('_');
            if (result.Length > 0 && char.IsDigit(result[0]))
            {
                result = "item_" + result;
            }
            return result;
        }

        private static string Singularize(string word)
        {
            if (word.Length <= 2)
            {
                return word;
            }

            if (word.EndsWith("ies", StringComparison.Ordinal) && word.Length > 3)
            {
                return word[..^3] + "y";
            }

            if (word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) && !word.EndsWith("us", StringComparison.Ordinal))
            {
                return word[..^1];
            }

            return word;
        }

        public static string ToPythonStringLiteral(string value, bool useSingleQuotes)
        {
            char quote = useSingleQuotes ? '\'' : '"';
            var sb = new StringBuilder(value.Length + 2);
            sb.Append(quote);

            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\0': sb.Append("\\x00"); break;
                    default:
                        if (c == quote)
                        {
                            sb.Append('\\');
                            sb.Append(quote);
                        }
                        else if (char.IsControl(c))
                        {
                            sb.Append($"\\u{(int)c:x4}");
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }

            sb.Append(quote);
            return sb.ToString();
        }

        private static string FormatJsonOrFallback(string? rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                return "{}";
            }

            try
            {
                using var doc = JsonDocument.Parse(rawJson, new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                });
                return JsonSerializer.Serialize(doc.RootElement, PrettyJsonOptions);
            }
            catch
            {
                return rawJson.Trim();
            }
        }
    }
}

