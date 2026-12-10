using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JSONhelper
{
    public enum CodeOutputFormat
    {
        ScriptFromFile,
        ScriptInlineJson,
        OneLinerFile,
        ExpressionOnly
    }

    internal static class CodeFormattingHelper
    {
        private static readonly JsonSerializerOptions PrettyOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private static readonly HashSet<string> CommonReserved = new(StringComparer.Ordinal)
        {
            "abstract", "as", "async", "await", "base", "bool", "break", "byte", "case", "catch",
            "char", "checked", "class", "const", "continue", "decimal", "default", "delegate",
            "do", "double", "else", "enum", "event", "explicit", "export", "extends", "extern",
            "false", "finally", "fixed", "float", "for", "foreach", "from", "func", "function",
            "goto", "if", "implements", "implicit", "import", "in", "int", "interface", "internal",
            "is", "let", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
            "override", "package", "params", "private", "protected", "public", "range", "readonly",
            "ref", "return", "sbyte", "sealed", "select", "short", "sizeof", "stackalloc", "static",
            "string", "struct", "super", "switch", "this", "throw", "true", "try", "type", "typeof",
            "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "var", "virtual", "void",
            "volatile", "while", "with", "yield",
            "data", "root", "json", "value", "values", "result", "item"
        };

        public static string FormatPrettyJson(string? rawJson)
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
                return JsonSerializer.Serialize(doc.RootElement, PrettyOptions);
            }
            catch
            {
                return rawJson.Trim();
            }
        }

        public static string AllocateLoopVar(string? hint, HashSet<string> usedVars)
        {
            string candidate = Singularize(Sanitize(hint ?? "item"));
            if (string.IsNullOrEmpty(candidate) || CommonReserved.Contains(candidate))
            {
                candidate = "item";
            }

            string finalName = candidate;
            int suffix = 2;
            while (!usedVars.Add(finalName))
            {
                finalName = $"{candidate}{suffix++}";
            }

            return finalName;
        }

        public static string? FindLastProperty(IReadOnlyList<PathSegment> segments)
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

        public static string SanitizeIdentifier(string name)
        {
            string s = Sanitize(name);
            if (string.IsNullOrEmpty(s))
            {
                return "value";
            }
            if (CommonReserved.Contains(s))
            {
                return "_" + s;
            }
            return s;
        }

        private static string Sanitize(string name)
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
    }

    public static class PowerShellQueryBuilder
    {
        public static string BuildExpression(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "$data";
            }

            if (entries.Count == 1)
            {
                return BuildSingleExpression("$data", entries[0].Segments, iterateArrays);
            }

            if (PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(), iterateArrays, out int prefixLen))
            {
                string prefixExpr = BuildSingleExpression("$data", entries[0].Segments.Take(prefixLen).ToList(), iterateArrays);
                var relative = entries.Select(e =>
                    (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList();

                if (multiSelectMode == JqMultiSelectMode.Object)
                {
                    // Use clean Select-Object when all relative paths are direct properties!
                    bool allDirectProps = relative.All(r => r.Item2.Count == 1 && r.Item2[0].IsProperty);
                    if (allDirectProps)
                    {
                        var propNames = relative.Select(r => FormatMemberName(r.Item2[0].PropertyName!));
                        return $"{prefixExpr} | Select-Object {string.Join(", ", propNames)}";
                    }

                    var keyed = PathAnalysisHelper.AssignUniqueKeys(relative);
                    var pairs = keyed.Select(k =>
                        $"{FormatMemberName(k.Key)} = {BuildSingleExpression("$_", k.Segments, iterateArrays)}");
                    return $"{prefixExpr} | ForEach-Object {{ [PSCustomObject]@{{ {string.Join("; ", pairs)} }} }}";
                }

                if (multiSelectMode == JqMultiSelectMode.Array)
                {
                    var items = relative.Select(r => BuildSingleExpression("$_", r.Item2, iterateArrays));
                    return $"{prefixExpr} | ForEach-Object {{ ,@({string.Join(", ", items)}) }}";
                }

                var lines = relative.Select(r => BuildSingleExpression("$_", r.Item2, iterateArrays));
                return $"{prefixExpr} | ForEach-Object {{ {string.Join("; ", lines)} }}";
            }

            if (multiSelectMode == JqMultiSelectMode.Object)
            {
                var keyed = PathAnalysisHelper.AssignUniqueKeys(entries);
                var pairs = keyed.Select(k =>
                    $"{FormatMemberName(k.Key)} = {BuildSingleExpression("$data", k.Segments, iterateArrays)}");
                return $"[PSCustomObject]@{{ {string.Join("; ", pairs)} }}";
            }

            var flatExprs = entries.Select(e => BuildSingleExpression("$data", e.Segments, iterateArrays));
            return multiSelectMode == JqMultiSelectMode.Array
                ? $"@({string.Join(", ", flatExprs)})"
                : string.Join("; ", flatExprs);
        }

        public static string BuildCode(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            string? rawJson,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            CodeOutputFormat format,
            string inputFileName)
        {
            string expr = BuildExpression(selectedFields, iterateArrays, multiSelectMode);
            if (format == CodeOutputFormat.ExpressionOnly)
            {
                return expr;
            }

            string fileName = string.IsNullOrWhiteSpace(inputFileName) ? "data.json" : inputFileName.Trim();
            string psFile = JqQueryBuilder.EscapePowerShellSingleQuoted(fileName);

            if (format == CodeOutputFormat.OneLinerFile)
            {
                if (expr.StartsWith("$data", StringComparison.Ordinal) && !expr.Contains("; ", StringComparison.Ordinal) && expr.IndexOf("$data", 5, StringComparison.Ordinal) < 0)
                {
                    string suffix = expr[5..];
                    return $"(Get-Content -Path {psFile} -Raw | ConvertFrom-Json){suffix}";
                }
                return $"$data = Get-Content -Path {psFile} -Raw | ConvertFrom-Json; {expr}";
            }

            var sb = new StringBuilder();
            if (format == CodeOutputFormat.ScriptFromFile)
            {
                sb.AppendLine($"$data = Get-Content -Path {psFile} -Raw | ConvertFrom-Json");
            }
            else
            {
                string pretty = CodeFormattingHelper.FormatPrettyJson(rawJson);
                if (!pretty.Contains("\n'@", StringComparison.Ordinal) && !pretty.StartsWith("'@", StringComparison.Ordinal))
                {
                    sb.AppendLine("$data = @'");
                    sb.AppendLine(pretty);
                    sb.AppendLine("'@ | ConvertFrom-Json");
                }
                else
                {
                    string compact = JqQueryBuilder.MinifyJson(rawJson);
                    sb.AppendLine($"$data = {JqQueryBuilder.EscapePowerShellSingleQuoted(compact)} | ConvertFrom-Json");
                }
            }

            sb.AppendLine();
            sb.AppendLine($"$result = {expr}");
            sb.Append("$result");
            return sb.ToString();
        }

        private static string BuildSingleExpression(
            string rootVar,
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays)
        {
            if (segments.Count == 0)
            {
                return rootVar;
            }

            var sb = new StringBuilder(rootVar);
            bool prevWasWildcard = false;

            foreach (var seg in segments)
            {
                if (seg.IsProperty)
                {
                    sb.Append('.').Append(FormatMemberName(seg.PropertyName!));
                    prevWasWildcard = false;
                }
                else if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    if (prevWasWildcard)
                    {
                        // Flatten nested array-of-arrays (e.g. .matrix[][])
                        sb.Append(" | ForEach-Object { $_ }");
                    }
                    // Single wildcard is handled naturally by PowerShell member enumeration
                    prevWasWildcard = true;
                }
                else if (seg.IsArrayIndex)
                {
                    sb.Append('[').Append(seg.ArrayIndex!.Value).Append(']');
                    prevWasWildcard = false;
                }
            }

            return sb.ToString();
        }

        private static string FormatMemberName(string name)
        {
            if (JqQueryBuilder.IsSimpleIdentifier(name))
            {
                return name;
            }
            return JqQueryBuilder.EscapePowerShellSingleQuoted(name);
        }
    }

    public static class JavaScriptQueryBuilder
    {
        public static string BuildExpression(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            bool useSingleQuotes = false)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "data";
            }

            if (entries.Count == 1)
            {
                return BuildSingleExpression(
                    "data",
                    entries[0].Segments,
                    safeAccess,
                    iterateArrays,
                    useSingleQuotes,
                    new HashSet<string>(StringComparer.Ordinal));
            }

            if (PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(), iterateArrays, out int prefixLen))
            {
                return BuildSharedPrefixMultiExpression(entries, prefixLen, safeAccess, iterateArrays, multiSelectMode, useSingleQuotes);
            }

            return BuildMultiValueBody(
                "data",
                entries,
                safeAccess,
                iterateArrays,
                multiSelectMode,
                useSingleQuotes,
                new HashSet<string>(StringComparer.Ordinal));
        }

        public static string BuildCode(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            string? rawJson,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            CodeOutputFormat format,
            string inputFileName)
        {
            if (format == CodeOutputFormat.ExpressionOnly)
            {
                return BuildExpression(selectedFields, safeAccess, iterateArrays, multiSelectMode);
            }

            string fileName = string.IsNullOrWhiteSpace(inputFileName) ? "data.json" : inputFileName.Trim();

            if (format == CodeOutputFormat.OneLinerFile)
            {
                string expr = BuildExpression(selectedFields, safeAccess, iterateArrays, multiSelectMode, useSingleQuotes: true);
                string fileLit = PythonQueryBuilder.ToPythonStringLiteral(fileName, useSingleQuotes: true);
                string js = $"const data = JSON.parse(require('node:fs').readFileSync({fileLit}, 'utf8')); console.log({expr});";
                return $"node -e {JqQueryBuilder.EscapeCmdDoubleQuoted(js)}";
            }

            string expression = BuildExpression(selectedFields, safeAccess, iterateArrays, multiSelectMode);
            var sb = new StringBuilder();

            if (format == CodeOutputFormat.ScriptFromFile)
            {
                string fileLit = PythonQueryBuilder.ToPythonStringLiteral(fileName, useSingleQuotes: false);
                sb.AppendLine("import { readFileSync } from \"node:fs\";");
                sb.AppendLine();
                sb.AppendLine($"const data = JSON.parse(readFileSync({fileLit}, \"utf8\"));");
            }
            else
            {
                string pretty = CodeFormattingHelper.FormatPrettyJson(rawJson);
                sb.AppendLine($"const data = {pretty};");
            }

            sb.AppendLine();
            sb.AppendLine($"const result = {expression};");
            sb.Append("console.log(result);");
            return sb.ToString();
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

            var chunks = SplitByWildcard(segments, iterateArrays);
            int wildcards = chunks.Count - 1;

            if (wildcards == 0)
            {
                return BuildDirectAccess(rootVar, chunks[0], safeAccess, useSingleQuotes);
            }

            // Single trailing wildcard (.name[] or .[]) -> the array itself!
            if (wildcards == 1 && chunks[1].Count == 0)
            {
                string arrExpr = BuildDirectAccess(rootVar, chunks[0], safeAccess, useSingleQuotes);
                return safeAccess ? $"({arrExpr} ?? [])" : arrExpr;
            }

            return BuildNestedMapChain(rootVar, chunks, 0, safeAccess, useSingleQuotes, usedVars);
        }

        private static string BuildNestedMapChain(
            string currentVar,
            List<List<PathSegment>> chunks,
            int index,
            bool safeAccess,
            bool useSingleQuotes,
            HashSet<string> usedVars)
        {
            string arrExpr = BuildDirectAccess(currentVar, chunks[index], safeAccess, useSingleQuotes);
            string safeArr = safeAccess ? $"({arrExpr} ?? [])" : arrExpr;
            string loopVar = CodeFormattingHelper.AllocateLoopVar(CodeFormattingHelper.FindLastProperty(chunks[index]), usedVars);

            bool isLastWildcard = index == chunks.Count - 2;
            if (isLastWildcard)
            {
                string leaf = BuildDirectAccess(loopVar, chunks[^1], safeAccess, useSingleQuotes);
                return $"{safeArr}.map({loopVar} => {leaf})";
            }

            // If next chunk is followed by a trailing empty wildcard (e.g. .users[].roles[]), flatMap directly!
            bool nextIsFinalTrailingEmpty = index == chunks.Count - 3 && chunks[^1].Count == 0;
            if (nextIsFinalTrailingEmpty)
            {
                string innerArr = BuildDirectAccess(loopVar, chunks[index + 1], safeAccess, useSingleQuotes);
                string safeInner = safeAccess ? $"({innerArr} ?? [])" : innerArr;
                return $"{safeArr}.flatMap({loopVar} => {safeInner})";
            }

            string nested = BuildNestedMapChain(loopVar, chunks, index + 1, safeAccess, useSingleQuotes, usedVars);
            return $"{safeArr}.flatMap({loopVar} => {nested})";
        }

        private static string BuildSharedPrefixMultiExpression(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            int prefixLen,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            bool useSingleQuotes)
        {
            var usedVars = new HashSet<string>(StringComparer.Ordinal);
            var prefixChunks = SplitByWildcard(entries[0].Segments.Take(prefixLen).ToList(), iterateArrays);
            // prefix always ends with a wildcard, so prefixChunks[^1] is empty; remove trailing empty chunk
            prefixChunks.RemoveAt(prefixChunks.Count - 1);

            var relative = entries.Select(e =>
                (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList();

            string BuildChain(string curVar, int idx)
            {
                string arrExpr = BuildDirectAccess(curVar, prefixChunks[idx], safeAccess, useSingleQuotes);
                string safeArr = safeAccess ? $"({arrExpr} ?? [])" : arrExpr;
                string loopVar = CodeFormattingHelper.AllocateLoopVar(CodeFormattingHelper.FindLastProperty(prefixChunks[idx]), usedVars);

                if (idx == prefixChunks.Count - 1)
                {
                    string body = BuildMultiValueBody(loopVar, relative, safeAccess, iterateArrays, multiSelectMode, useSingleQuotes, usedVars);
                    string arrowBody = body.StartsWith('{') ? $"({body})" : body;
                    return $"{safeArr}.map({loopVar} => {arrowBody})";
                }

                return $"{safeArr}.flatMap({loopVar} => {BuildChain(loopVar, idx + 1)})";
            }

            return BuildChain("data", 0);
        }

        private static string BuildMultiValueBody(
            string rootVar,
            IReadOnlyList<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> items,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode mode,
            bool useSingleQuotes,
            HashSet<string> usedVars)
        {
            if (mode == JqMultiSelectMode.Object)
            {
                var keyed = PathAnalysisHelper.AssignUniqueKeys(items);
                var pairs = keyed.Select(k =>
                {
                    string keyFormatted = JqQueryBuilder.IsSimpleIdentifier(k.Key)
                        ? k.Key
                        : PythonQueryBuilder.ToPythonStringLiteral(k.Key, useSingleQuotes);
                    string val = BuildSingleExpression(rootVar, k.Segments, safeAccess, iterateArrays, useSingleQuotes, new HashSet<string>(usedVars, StringComparer.Ordinal));
                    return $"{keyFormatted}: {val}";
                });
                return "{ " + string.Join(", ", pairs) + " }";
            }

            var exprs = items.Select(i =>
                BuildSingleExpression(rootVar, i.Segments, safeAccess, iterateArrays, useSingleQuotes, new HashSet<string>(usedVars, StringComparer.Ordinal)));
            return "[" + string.Join(", ", exprs) + "]";
        }

        private static string BuildDirectAccess(
            string baseExpr,
            IReadOnlyList<PathSegment> segments,
            bool safeAccess,
            bool useSingleQuotes)
        {
            var sb = new StringBuilder(baseExpr);
            string opt = safeAccess ? "?." : ".";
            string optBracket = safeAccess ? "?.[" : "[";

            foreach (var seg in segments)
            {
                if (seg.IsProperty)
                {
                    string prop = seg.PropertyName!;
                    if (JqQueryBuilder.IsSimpleIdentifier(prop))
                    {
                        sb.Append(opt).Append(prop);
                    }
                    else
                    {
                        sb.Append(optBracket).Append(PythonQueryBuilder.ToPythonStringLiteral(prop, useSingleQuotes)).Append(']');
                    }
                }
                else if (seg.IsArrayIndex)
                {
                    sb.Append(optBracket).Append(seg.ArrayIndex!.Value).Append(']');
                }
            }

            return sb.ToString();
        }

        private static List<List<PathSegment>> SplitByWildcard(IReadOnlyList<PathSegment> segments, bool iterateArrays)
        {
            var chunks = new List<List<PathSegment>>();
            var cur = new List<PathSegment>();
            foreach (var seg in segments)
            {
                if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    chunks.Add(cur);
                    cur = [];
                }
                else
                {
                    cur.Add(seg);
                }
            }
            chunks.Add(cur);
            return chunks;
        }
    }

    public static class CSharpQueryBuilder
    {
        public static string BuildExpression(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "root";
            }

            if (entries.Count == 1)
            {
                return BuildSingleExpression("root", entries[0].Segments, safeAccess, iterateArrays, new HashSet<string>(StringComparer.Ordinal));
            }

            if (PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(), iterateArrays, out int prefixLen))
            {
                return BuildSharedPrefixMultiExpression(entries, prefixLen, safeAccess, iterateArrays, multiSelectMode);
            }

            return BuildMultiValueBody("root", entries, safeAccess, iterateArrays, multiSelectMode, new HashSet<string>(StringComparer.Ordinal));
        }

        public static string BuildCode(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            string? rawJson,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            CodeOutputFormat format,
            string inputFileName)
        {
            string expr = BuildExpression(selectedFields, safeAccess, iterateArrays, multiSelectMode);
            if (format == CodeOutputFormat.ExpressionOnly)
            {
                return expr;
            }

            string fileName = string.IsNullOrWhiteSpace(inputFileName) ? "data.json" : inputFileName.Trim();
            bool isEnumerable = IsEnumerableResult(selectedFields, iterateArrays);

            var sb = new StringBuilder();
            sb.AppendLine("using System.Text.Json.Nodes;");
            sb.AppendLine();

            if (format == CodeOutputFormat.ScriptFromFile)
            {
                string fileLit = PythonQueryBuilder.ToPythonStringLiteral(fileName, useSingleQuotes: false);
                sb.AppendLine($"var root = JsonNode.Parse(File.ReadAllText({fileLit}))!;");
            }
            else
            {
                string pretty = CodeFormattingHelper.FormatPrettyJson(rawJson);
                if (!pretty.Contains("\"\"\"", StringComparison.Ordinal))
                {
                    sb.AppendLine("var json = \"\"\"");
                    sb.AppendLine(pretty);
                    sb.AppendLine("\"\"\";");
                    sb.AppendLine("var root = JsonNode.Parse(json)!;");
                }
                else
                {
                    string compact = JqQueryBuilder.MinifyJson(rawJson);
                    sb.AppendLine($"var root = JsonNode.Parse({PythonQueryBuilder.ToPythonStringLiteral(compact, false)})!;");
                }
            }

            sb.AppendLine();
            if (isEnumerable)
            {
                sb.AppendLine($"var values = {expr};");
                sb.AppendLine("foreach (var item in values)");
                sb.AppendLine("{");
                sb.AppendLine("    Console.WriteLine(item);");
                sb.Append('}');
            }
            else
            {
                sb.AppendLine($"var value = {expr};");
                sb.Append("Console.WriteLine(value);");
            }

            return sb.ToString();
        }

        private static bool IsEnumerableResult(IReadOnlyList<JsonFieldInfo> selectedFields, bool iterateArrays)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 1)
            {
                return entries[0].Segments.Any(s => PathAnalysisHelper.IsWildcardStep(s, iterateArrays));
            }
            return entries.Count > 1 && PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                entries.Select(e => e.Segments).ToList(), iterateArrays, out _);
        }

        private static string BuildSingleExpression(
            string rootVar,
            IReadOnlyList<PathSegment> segments,
            bool safeAccess,
            bool iterateArrays,
            HashSet<string> usedVars)
        {
            if (segments.Count == 0)
            {
                return rootVar;
            }

            var chunks = SplitByWildcard(segments, iterateArrays);
            int wildcards = chunks.Count - 1;

            if (wildcards == 0)
            {
                return BuildDirectAccess(rootVar, chunks[0], safeAccess);
            }

            if (wildcards == 1 && chunks[1].Count == 0)
            {
                string arrNode = BuildDirectAccess(rootVar, chunks[0], safeAccess);
                return WrapAsArray(arrNode, safeAccess);
            }

            return BuildNestedLinqChain(rootVar, chunks, 0, safeAccess, usedVars);
        }

        private static string BuildNestedLinqChain(
            string currentVar,
            List<List<PathSegment>> chunks,
            int index,
            bool safeAccess,
            HashSet<string> usedVars)
        {
            string arrExpr = WrapAsArray(BuildDirectAccess(currentVar, chunks[index], safeAccess), safeAccess);
            string loopVar = CodeFormattingHelper.AllocateLoopVar(CodeFormattingHelper.FindLastProperty(chunks[index]), usedVars);

            bool isLastWildcard = index == chunks.Count - 2;
            if (isLastWildcard)
            {
                string leaf = BuildDirectAccess(loopVar, chunks[^1], safeAccess);
                return $"{arrExpr}.Select({loopVar} => {leaf})";
            }

            bool nextIsFinalTrailingEmpty = index == chunks.Count - 3 && chunks[^1].Count == 0;
            if (nextIsFinalTrailingEmpty)
            {
                string innerArr = WrapAsArray(BuildDirectAccess(loopVar, chunks[index + 1], safeAccess), safeAccess);
                return $"{arrExpr}.SelectMany({loopVar} => {innerArr})";
            }

            string nested = BuildNestedLinqChain(loopVar, chunks, index + 1, safeAccess, usedVars);
            return $"{arrExpr}.SelectMany({loopVar} => {nested})";
        }

        private static string BuildSharedPrefixMultiExpression(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            int prefixLen,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode)
        {
            var usedVars = new HashSet<string>(StringComparer.Ordinal);
            var prefixChunks = SplitByWildcard(entries[0].Segments.Take(prefixLen).ToList(), iterateArrays);
            prefixChunks.RemoveAt(prefixChunks.Count - 1);

            var relative = entries.Select(e =>
                (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList();

            string BuildChain(string curVar, int idx)
            {
                string arrExpr = WrapAsArray(BuildDirectAccess(curVar, prefixChunks[idx], safeAccess), safeAccess);
                string loopVar = CodeFormattingHelper.AllocateLoopVar(CodeFormattingHelper.FindLastProperty(prefixChunks[idx]), usedVars);

                if (idx == prefixChunks.Count - 1)
                {
                    string body = BuildMultiValueBody(loopVar, relative, safeAccess, iterateArrays, multiSelectMode, usedVars);
                    return $"{arrExpr}.Select({loopVar} => {body})";
                }

                return $"{arrExpr}.SelectMany({loopVar} => {BuildChain(loopVar, idx + 1)})";
            }

            return BuildChain("root", 0);
        }

        private static string BuildMultiValueBody(
            string rootVar,
            IReadOnlyList<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> items,
            bool safeAccess,
            bool iterateArrays,
            JqMultiSelectMode mode,
            HashSet<string> usedVars)
        {
            if (mode == JqMultiSelectMode.Object)
            {
                var keyed = PathAnalysisHelper.AssignUniqueKeys(items);
                var props = keyed.Select(k =>
                {
                    string propId = CodeFormattingHelper.SanitizeIdentifier(k.Key);
                    string val = BuildSingleExpression(rootVar, k.Segments, safeAccess, iterateArrays, new HashSet<string>(usedVars, StringComparer.Ordinal));
                    return $"{propId} = {val}";
                });
                return "new { " + string.Join(", ", props) + " }";
            }

            var exprs = items.Select(i =>
                BuildSingleExpression(rootVar, i.Segments, safeAccess, iterateArrays, new HashSet<string>(usedVars, StringComparer.Ordinal)));

            return mode == JqMultiSelectMode.Array
                ? "new[] { " + string.Join(", ", exprs) + " }"
                : "(" + string.Join(", ", exprs) + ")";
        }

        private static string WrapAsArray(string nodeExpr, bool safeAccess) =>
            safeAccess ? $"({nodeExpr} as JsonArray ?? [])" : $"{nodeExpr}!.AsArray()";

        private static string BuildDirectAccess(string baseExpr, IReadOnlyList<PathSegment> segments, bool safeAccess)
        {
            var sb = new StringBuilder(baseExpr);
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                string prefix = safeAccess ? "?[" : (i == 0 ? "[" : "![");
                if (seg.IsProperty)
                {
                    sb.Append(prefix).Append(PythonQueryBuilder.ToPythonStringLiteral(seg.PropertyName!, false)).Append(']');
                }
                else if (seg.IsArrayIndex)
                {
                    sb.Append(prefix).Append(seg.ArrayIndex!.Value).Append(']');
                }
            }
            return sb.ToString();
        }

        private static List<List<PathSegment>> SplitByWildcard(IReadOnlyList<PathSegment> segments, bool iterateArrays)
        {
            var chunks = new List<List<PathSegment>>();
            var cur = new List<PathSegment>();
            foreach (var seg in segments)
            {
                if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    chunks.Add(cur);
                    cur = [];
                }
                else
                {
                    cur.Add(seg);
                }
            }
            chunks.Add(cur);
            return chunks;
        }
    }

    public static class GoGjsonQueryBuilder
    {
        public static string BuildPath(IReadOnlyList<JsonFieldInfo> selectedFields, bool iterateArrays)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "@this";
            }

            if (entries.Count == 1)
            {
                return BuildSingleGjsonPath(entries[0].Segments, iterateArrays);
            }

            return string.Join(", ", entries.Select(e => BuildSingleGjsonPath(e.Segments, iterateArrays)));
        }

        public static string BuildCode(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            string? rawJson,
            bool iterateArrays,
            CodeOutputFormat format,
            string inputFileName)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (format == CodeOutputFormat.ExpressionOnly)
            {
                return BuildPath(selectedFields, iterateArrays);
            }

            string fileName = string.IsNullOrWhiteSpace(inputFileName) ? "data.json" : inputFileName.Trim();
            var sb = new StringBuilder();
            sb.AppendLine("package main");
            sb.AppendLine();
            sb.AppendLine("import (");
            sb.AppendLine("\t\"fmt\"");
            if (format == CodeOutputFormat.ScriptFromFile)
            {
                sb.AppendLine("\t\"os\"");
            }
            sb.AppendLine("\t\"github.com/tidwall/gjson\"");
            sb.AppendLine(")");
            sb.AppendLine();
            sb.AppendLine("func main() {");

            if (format == CodeOutputFormat.ScriptFromFile)
            {
                sb.AppendLine($"\tb, err := os.ReadFile({PythonQueryBuilder.ToPythonStringLiteral(fileName, false)})");
                sb.AppendLine("\tif err != nil {");
                sb.AppendLine("\t\tpanic(err)");
                sb.AppendLine("\t}");
                sb.AppendLine("\tdata := string(b)");
            }
            else
            {
                string pretty = CodeFormattingHelper.FormatPrettyJson(rawJson);
                if (!pretty.Contains('`'))
                {
                    sb.AppendLine($"\tdata := `{pretty}`");
                }
                else
                {
                    string compact = JqQueryBuilder.MinifyJson(rawJson);
                    sb.AppendLine($"\tdata := {PythonQueryBuilder.ToPythonStringLiteral(compact, false)}");
                }
            }

            sb.AppendLine();

            if (entries.Count <= 1)
            {
                string path = entries.Count == 0 ? "@this" : BuildSingleGjsonPath(entries[0].Segments, iterateArrays);
                bool isArrayResult = entries.Count == 1 && entries[0].Segments.Any(s => PathAnalysisHelper.IsWildcardStep(s, iterateArrays));
                sb.AppendLine($"\tresult := gjson.Get(data, {PythonQueryBuilder.ToPythonStringLiteral(path, false)})");
                if (isArrayResult)
                {
                    sb.AppendLine("\tfor _, item := range result.Array() {");
                    sb.AppendLine("\t\tfmt.Println(item.String())");
                    sb.AppendLine("\t}");
                }
                else
                {
                    sb.AppendLine("\tfmt.Println(result.String())");
                }
            }
            else
            {
                var pathLits = entries.Select(e =>
                    PythonQueryBuilder.ToPythonStringLiteral(BuildSingleGjsonPath(e.Segments, iterateArrays), false));
                sb.AppendLine($"\tresults := gjson.GetMany(data, {string.Join(", ", pathLits)})");
                sb.AppendLine("\tfor _, r := range results {");
                sb.AppendLine("\t\tfmt.Println(r.String())");
                sb.AppendLine("\t}");
            }

            sb.Append('}');
            return sb.ToString();
        }

        private static string BuildSingleGjsonPath(IReadOnlyList<PathSegment> segments, bool iterateArrays)
        {
            if (segments.Count == 0)
            {
                return "@this";
            }

            var parts = new List<string>();
            int wildcardCount = 0;

            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                bool isLast = i == segments.Count - 1;

                if (seg.IsProperty)
                {
                    parts.Add(EscapeGjsonSegment(seg.PropertyName!));
                }
                else if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    wildcardCount++;
                    // Trailing wildcard on a property (e.g. .name[] or .users[].roles[]) already returns an array in gjson!
                    if (!isLast)
                    {
                        parts.Add("#");
                    }
                    else if (parts.Count == 0)
                    {
                        parts.Add("@this");
                    }
                }
                else if (seg.IsArrayIndex)
                {
                    parts.Add(seg.ArrayIndex!.Value.ToString());
                }
            }

            string path = string.Join(".", parts);
            if (wildcardCount >= 2)
            {
                path += "|@flatten";
            }

            return path;
        }

        private static string EscapeGjsonSegment(string name)
        {
            return Regex.Replace(name, @"([\\.*?#@|!])", @"\$1");
        }
    }
}

