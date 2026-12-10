using System.Text;
using System.Text.RegularExpressions;

namespace JSONhelper
{
    public enum JsonPathTarget
    {
        Standard,
        Kubectl,
        PostgresJsonbPathQuery,
        MySqlSqliteJsonExtract
    }

    public enum JmesPathTarget
    {
        Standard,
        AwsCli,
        AzureCli
    }

    public enum SqlDialect
    {
        PostgreSql,
        SqlServer,
        MySql,
        Sqlite
    }

    internal static class PathAnalysisHelper
    {
        public static List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> DeduplicateEffectiveFields(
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

        public static bool TryFindCommonWildcardPrefixLength(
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

        public static bool IsWildcardStep(PathSegment seg, bool iterateArrays) =>
            seg.IsArrayWildcard || (iterateArrays && seg.IsArrayIndex);

        public static List<(string Key, JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> AssignUniqueKeys(
            IReadOnlyList<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> items)
        {
            var used = new Dictionary<string, int>(StringComparer.Ordinal);
            var result = new List<(string, JsonFieldInfo, IReadOnlyList<PathSegment>)>(items.Count);

            foreach (var (field, segs) in items)
            {
                string baseKey = field.GetPreferredKeyName();
                string key = baseKey;
                if (used.TryGetValue(baseKey, out int count))
                {
                    count++;
                    used[baseKey] = count;
                    key = $"{baseKey}_{count}";
                }
                else
                {
                    used[baseKey] = 1;
                }
                result.Add((key, field, segs));
            }

            return result;
        }
    }

    public static class JsonPathQueryBuilder
    {
        public static string BuildPath(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            bool useDoubleQuotesForSpecialKeys = false)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "$";
            }

            if (entries.Count == 1)
            {
                return BuildSinglePath(entries[0].Segments, iterateArrays, useDoubleQuotesForSpecialKeys);
            }

            // If all entries are sibling properties under the same parent, emit JSONPath union $...['a','b']
            if (!useDoubleQuotesForSpecialKeys && TryBuildSiblingUnion(entries, iterateArrays, out string unionPath))
            {
                return unionPath;
            }

            return string.Join(", ", entries.Select(e => BuildSinglePath(e.Segments, iterateArrays, useDoubleQuotesForSpecialKeys)));
        }

        public static string BuildUsage(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            JsonPathTarget target)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);

            return target switch
            {
                JsonPathTarget.Kubectl => BuildKubectl(entries, iterateArrays),
                JsonPathTarget.PostgresJsonbPathQuery => BuildPostgresJsonPath(entries, iterateArrays),
                JsonPathTarget.MySqlSqliteJsonExtract => BuildSqlJsonExtract(entries, iterateArrays),
                _ => BuildPath(selectedFields, iterateArrays, useDoubleQuotesForSpecialKeys: false)
            };
        }

        private static string BuildKubectl(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            if (entries.Count == 0)
            {
                return "kubectl get <resource> -o jsonpath=\"{$}\"";
            }

            if (entries.Count == 1)
            {
                string inner = BuildSinglePath(entries[0].Segments, iterateArrays, useDoubleQuotesForSpecialKeys: false);
                // kubectl jsonpath strips leading '$'
                string stripped = inner.StartsWith('$') ? inner[1..] : inner;
                if (string.IsNullOrEmpty(stripped))
                {
                    stripped = ".";
                }
                return $"kubectl get <resource> -o jsonpath=\"{{{stripped}}}\"";
            }

            var parts = entries.Select(e =>
            {
                string inner = BuildSinglePath(e.Segments, iterateArrays, useDoubleQuotesForSpecialKeys: false);
                string stripped = inner.StartsWith('$') ? inner[1..] : inner;
                return $"{{{stripped}}}";
            });

            return $"kubectl get <resource> -o jsonpath=\"{string.Join("\\t", parts)}{{\\'\\n\\'}}\"";
        }

        private static string BuildPostgresJsonPath(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            if (entries.Count <= 1)
            {
                string path = entries.Count == 0
                    ? "$"
                    : BuildSinglePath(entries[0].Segments, iterateArrays, useDoubleQuotesForSpecialKeys: true);
                return $"SELECT jsonb_path_query(payload, '{path.Replace("'", "''")}')\r\nFROM my_table;";
            }

            var cols = PathAnalysisHelper.AssignUniqueKeys(entries).Select(item =>
            {
                string path = BuildSinglePath(item.Segments, iterateArrays, useDoubleQuotesForSpecialKeys: true);
                string alias = SqlQueryBuilder.QuotePgIdentifier(item.Key);
                return $"    jsonb_path_query_array(payload, '{path.Replace("'", "''")}') AS {alias}";
            });

            return "SELECT\r\n" + string.Join(",\r\n", cols) + "\r\nFROM my_table;";
        }

        private static string BuildSqlJsonExtract(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            if (entries.Count <= 1)
            {
                string path = entries.Count == 0
                    ? "$"
                    : BuildSinglePath(entries[0].Segments, iterateArrays, useDoubleQuotesForSpecialKeys: true);
                return $"SELECT JSON_EXTRACT(payload, '{path.Replace("'", "''")}')\r\nFROM my_table;";
            }

            var cols = PathAnalysisHelper.AssignUniqueKeys(entries).Select(item =>
            {
                string path = BuildSinglePath(item.Segments, iterateArrays, useDoubleQuotesForSpecialKeys: true);
                return $"    JSON_EXTRACT(payload, '{path.Replace("'", "''")}') AS {SqlQueryBuilder.QuotePgIdentifier(item.Key)}";
            });

            return "SELECT\r\n" + string.Join(",\r\n", cols) + "\r\nFROM my_table;";
        }

        private static bool TryBuildSiblingUnion(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays,
            out string unionPath)
        {
            unionPath = string.Empty;
            if (entries.Count < 2)
            {
                return false;
            }

            int len = entries[0].Segments.Count;
            if (len == 0 || !entries.All(e => e.Segments.Count == len && e.Segments[^1].IsProperty))
            {
                return false;
            }

            var prefix = entries[0].Segments.Take(len - 1).ToList();
            string prefixPath = BuildSinglePath(prefix, iterateArrays, useDoubleQuotesForSpecialKeys: false);

            for (int i = 1; i < entries.Count; i++)
            {
                string otherPrefix = BuildSinglePath(entries[i].Segments.Take(len - 1).ToList(), iterateArrays, useDoubleQuotesForSpecialKeys: false);
                if (!string.Equals(prefixPath, otherPrefix, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            var keys = entries.Select(e => "'" + EscapeSingle(e.Segments[^1].PropertyName!) + "'");
            unionPath = $"{prefixPath}[{string.Join(",", keys)}]";
            return true;
        }

        public static string BuildSinglePath(
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays,
            bool useDoubleQuotesForSpecialKeys)
        {
            var sb = new StringBuilder("$");
            foreach (var seg in segments)
            {
                if (seg.IsProperty)
                {
                    string prop = seg.PropertyName!;
                    if (JqQueryBuilder.IsSimpleIdentifier(prop))
                    {
                        sb.Append('.').Append(prop);
                    }
                    else if (useDoubleQuotesForSpecialKeys)
                    {
                        sb.Append(".\"").Append(EscapeDouble(prop)).Append('"');
                    }
                    else
                    {
                        sb.Append("['").Append(EscapeSingle(prop)).Append("']");
                    }
                }
                else if (seg.IsArrayWildcard || (iterateArrays && seg.IsArrayIndex))
                {
                    sb.Append("[*]");
                }
                else if (seg.IsArrayIndex)
                {
                    sb.Append('[').Append(seg.ArrayIndex!.Value).Append(']');
                }
            }

            return sb.ToString();
        }

        private static string EscapeSingle(string s) => s.Replace("\\", "\\\\").Replace("'", "\\'");
        private static string EscapeDouble(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }

    public static class JmesPathQueryBuilder
    {
        public static string BuildExpression(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "@";
            }

            if (entries.Count == 1)
            {
                return BuildSinglePath(entries[0].Segments, iterateArrays);
            }

            if (PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(),
                    iterateArrays,
                    out int prefixLen))
            {
                string prefix = BuildSinglePath(entries[0].Segments.Take(prefixLen).ToList(), iterateArrays);
                var relative = entries.Select(e =>
                    (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList();
                string body = BuildMultiSelectBody(relative, iterateArrays, multiSelectMode);
                return $"{prefix}.{body}";
            }

            return BuildMultiSelectBody(entries, iterateArrays, multiSelectMode);
        }

        public static string BuildCommand(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            JqMultiSelectMode multiSelectMode,
            JmesPathTarget target)
        {
            string expr = BuildExpression(selectedFields, iterateArrays, multiSelectMode);
            string escaped = JqQueryBuilder.EscapeBashSingleQuoted(expr);

            return target switch
            {
                JmesPathTarget.AwsCli => $"aws <service> <command> --query {escaped} --output text",
                JmesPathTarget.AzureCli => $"az <group> <command> --query {escaped} -o tsv",
                _ => expr
            };
        }

        private static string BuildMultiSelectBody(
            IReadOnlyList<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> items,
            bool iterateArrays,
            JqMultiSelectMode mode)
        {
            if (mode == JqMultiSelectMode.Object)
            {
                var keyed = PathAnalysisHelper.AssignUniqueKeys(items);
                var pairs = keyed.Select(k =>
                    $"{FormatIdentifier(k.Key)}: {BuildSinglePath(k.Segments, iterateArrays)}");
                return "{" + string.Join(", ", pairs) + "}";
            }

            var exprs = items.Select(i => BuildSinglePath(i.Segments, iterateArrays));
            return "[" + string.Join(", ", exprs) + "]";
        }

        private static string BuildSinglePath(IReadOnlyList<PathSegment> segments, bool iterateArrays)
        {
            if (segments.Count == 0)
            {
                return "@";
            }

            var sb = new StringBuilder();
            for (int i = 0; i < segments.Count; i++)
            {
                var seg = segments[i];
                if (seg.IsProperty)
                {
                    if (sb.Length > 0)
                    {
                        sb.Append('.');
                    }
                    sb.Append(FormatIdentifier(seg.PropertyName!));
                }
                else if (seg.IsArrayWildcard || (iterateArrays && seg.IsArrayIndex))
                {
                    sb.Append("[]");
                }
                else if (seg.IsArrayIndex)
                {
                    sb.Append('[').Append(seg.ArrayIndex!.Value).Append(']');
                }
            }

            return sb.ToString();
        }

        private static string FormatIdentifier(string name)
        {
            if (JqQueryBuilder.IsSimpleIdentifier(name))
            {
                return name;
            }
            return "\"" + name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }

    public static class SqlQueryBuilder
    {
        public static string BuildExpression(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            SqlDialect dialect)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "payload";
            }

            return dialect switch
            {
                SqlDialect.PostgreSql => BuildPgSingleExpr("payload", entries[0].Segments, iterateArrays, asText: true),
                SqlDialect.SqlServer => $"JSON_VALUE(payload, '{JsonPathQueryBuilder.BuildSinglePath(entries[0].Segments, iterateArrays, true).Replace("'", "''")}')",
                SqlDialect.MySql => $"JSON_UNQUOTE(JSON_EXTRACT(payload, '{JsonPathQueryBuilder.BuildSinglePath(entries[0].Segments, iterateArrays, true).Replace("'", "''")}'))",
                SqlDialect.Sqlite => $"json_extract(payload, '{JsonPathQueryBuilder.BuildSinglePath(entries[0].Segments, iterateArrays, true).Replace("'", "''")}')",
                _ => "payload"
            };
        }

        public static string BuildQuery(
            IReadOnlyList<JsonFieldInfo> selectedFields,
            bool iterateArrays,
            SqlDialect dialect)
        {
            var entries = PathAnalysisHelper.DeduplicateEffectiveFields(selectedFields, iterateArrays);
            if (entries.Count == 0)
            {
                return "SELECT payload\r\nFROM my_table;";
            }

            return dialect switch
            {
                SqlDialect.PostgreSql => BuildPostgresQuery(entries, iterateArrays),
                SqlDialect.SqlServer => BuildSqlServerQuery(entries, iterateArrays),
                SqlDialect.MySql => BuildMySqlQuery(entries, iterateArrays),
                SqlDialect.Sqlite => BuildSqliteQuery(entries, iterateArrays),
                _ => "SELECT payload\r\nFROM my_table;"
            };
        }

        private static string BuildPostgresQuery(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            if (entries.Count == 1 && entries[0].Segments.Any(s => PathAnalysisHelper.IsWildcardStep(s, iterateArrays)))
            {
                var (fromClauses, elemAlias, tailSegments) = BuildPgUnnestChain("payload", entries[0].Segments, iterateArrays);
                string selectExpr = tailSegments.Count == 0
                    ? $"{elemAlias} #>> '{{}}'"
                    : BuildPgSingleExpr(elemAlias, tailSegments, iterateArrays, asText: true);
                string colAlias = QuotePgIdentifier(entries[0].Field.GetPreferredKeyName());

                var sb = new StringBuilder();
                sb.AppendLine($"SELECT {selectExpr} AS {colAlias}");
                sb.AppendLine("FROM my_table");
                foreach (var join in fromClauses)
                {
                    sb.AppendLine(join);
                }
                return sb.ToString().TrimEnd() + ";";
            }

            if (entries.Count > 1 && PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(), iterateArrays, out int prefixLen))
            {
                var prefixSegs = entries[0].Segments.Take(prefixLen).ToList();
                var (fromClauses, elemAlias, _) = BuildPgUnnestChain("payload", prefixSegs, iterateArrays);
                var keyed = PathAnalysisHelper.AssignUniqueKeys(
                    entries.Select(e => (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList());

                var selectCols = keyed.Select(k =>
                    $"    {BuildPgSingleExpr(elemAlias, k.Segments, iterateArrays, asText: true)} AS {QuotePgIdentifier(k.Key)}");

                var sb = new StringBuilder();
                sb.AppendLine("SELECT");
                sb.AppendLine(string.Join(",\r\n", selectCols));
                sb.AppendLine("FROM my_table");
                foreach (var join in fromClauses)
                {
                    sb.AppendLine(join);
                }
                return sb.ToString().TrimEnd() + ";";
            }

            var flatCols = PathAnalysisHelper.AssignUniqueKeys(entries).Select(k =>
                $"    {BuildPgSingleExpr("payload", k.Segments, iterateArrays, asText: true)} AS {QuotePgIdentifier(k.Key)}");

            return "SELECT\r\n" + string.Join(",\r\n", flatCols) + "\r\nFROM my_table;";
        }

        private static (List<string> Joins, string LastAlias, List<PathSegment> Tail) BuildPgUnnestChain(
            string rootExpr,
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays)
        {
            var joins = new List<string>();
            var current = new List<PathSegment>();
            string currentVar = rootExpr;
            int step = 0;

            foreach (var seg in segments)
            {
                if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    step++;
                    string arrExpr = BuildPgSingleExpr(currentVar, current, iterateArrays, asText: false);
                    string alias = step == 1 ? "elem" : $"elem_{step}";
                    joins.Add($"CROSS JOIN LATERAL jsonb_array_elements({arrExpr}) AS {alias}");
                    currentVar = alias;
                    current = [];
                }
                else
                {
                    current.Add(seg);
                }
            }

            return (joins, currentVar, current);
        }

        private static string BuildPgSingleExpr(
            string rootVar,
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays,
            bool asText)
        {
            if (segments.Count == 0)
            {
                return rootVar;
            }

            var sb = new StringBuilder(rootVar);
            for (int i = 0; i < segments.Count; i++)
            {
                bool isLast = i == segments.Count - 1;
                string op = isLast && asText ? "->>" : "->";
                var seg = segments[i];
                if (seg.IsProperty)
                {
                    sb.Append(op).Append('\'').Append(seg.PropertyName!.Replace("'", "''")).Append('\'');
                }
                else if (seg.IsArrayIndex && !iterateArrays)
                {
                    sb.Append(op).Append(seg.ArrayIndex!.Value);
                }
                else
                {
                    // Fallback to jsonb_path_query for inline wildcard
                    string jpath = JsonPathQueryBuilder.BuildSinglePath(segments, iterateArrays, true).Replace("'", "''");
                    return $"jsonb_path_query_array({rootVar}, '{jpath}')";
                }
            }

            return sb.ToString();
        }

        private static string BuildSqlServerQuery(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            if (entries.Count == 1 && entries[0].Segments.Any(s => PathAnalysisHelper.IsWildcardStep(s, iterateArrays)))
            {
                var (joins, lastAlias, tail) = BuildSqlServerOpenJsonChain("payload", entries[0].Segments, iterateArrays);
                string colAlias = QuoteSqlServerIdentifier(entries[0].Field.GetPreferredKeyName());
                string selectExpr = tail.Count == 0
                    ? $"{lastAlias}.[value]"
                    : $"JSON_VALUE({lastAlias}.[value], '{JsonPathQueryBuilder.BuildSinglePath(tail, iterateArrays, true).Replace("'", "''")}')";

                var sb = new StringBuilder();
                sb.AppendLine($"SELECT {selectExpr} AS {colAlias}");
                sb.AppendLine("FROM my_table");
                foreach (var j in joins)
                {
                    sb.AppendLine(j);
                }
                return sb.ToString().TrimEnd() + ";";
            }

            if (entries.Count > 1 && PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(), iterateArrays, out int prefixLen))
            {
                var (joins, lastAlias, _) = BuildSqlServerOpenJsonChain("payload", entries[0].Segments.Take(prefixLen).ToList(), iterateArrays);
                var keyed = PathAnalysisHelper.AssignUniqueKeys(
                    entries.Select(e => (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList());

                var selectCols = keyed.Select(k =>
                {
                    string path = JsonPathQueryBuilder.BuildSinglePath(k.Segments, iterateArrays, true).Replace("'", "''");
                    string expr = k.Segments.Count == 0 ? $"{lastAlias}.[value]" : $"JSON_VALUE({lastAlias}.[value], '{path}')";
                    return $"    {expr} AS {QuoteSqlServerIdentifier(k.Key)}";
                });

                var sb = new StringBuilder();
                sb.AppendLine("SELECT");
                sb.AppendLine(string.Join(",\r\n", selectCols));
                sb.AppendLine("FROM my_table");
                foreach (var j in joins)
                {
                    sb.AppendLine(j);
                }
                return sb.ToString().TrimEnd() + ";";
            }

            var flatCols = PathAnalysisHelper.AssignUniqueKeys(entries).Select(k =>
            {
                string path = JsonPathQueryBuilder.BuildSinglePath(k.Segments, iterateArrays, true).Replace("'", "''");
                return $"    JSON_VALUE(payload, '{path}') AS {QuoteSqlServerIdentifier(k.Key)}";
            });

            return "SELECT\r\n" + string.Join(",\r\n", flatCols) + "\r\nFROM my_table;";
        }

        private static (List<string> Joins, string LastAlias, List<PathSegment> Tail) BuildSqlServerOpenJsonChain(
            string rootExpr,
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays)
        {
            var joins = new List<string>();
            var current = new List<PathSegment>();
            string currentVar = rootExpr;
            int step = 0;

            foreach (var seg in segments)
            {
                if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    step++;
                    string alias = step == 1 ? "item" : $"item_{step}";
                    string path = JsonPathQueryBuilder.BuildSinglePath(current, iterateArrays, true).Replace("'", "''");
                    string openJson = current.Count == 0
                        ? $"OPENJSON({currentVar})"
                        : $"OPENJSON({currentVar}, '{path}')";
                    joins.Add($"CROSS APPLY {openJson} AS {alias}");
                    currentVar = $"{alias}.[value]";
                    current = [];
                }
                else
                {
                    current.Add(seg);
                }
            }

            string finalAlias = step == 1 ? "item" : $"item_{step}";
            return (joins, finalAlias, current);
        }

        private static string BuildMySqlQuery(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            var cols = PathAnalysisHelper.AssignUniqueKeys(entries).Select(k =>
            {
                string path = JsonPathQueryBuilder.BuildSinglePath(k.Segments, iterateArrays, true).Replace("'", "''");
                bool hasWildcard = k.Segments.Any(s => PathAnalysisHelper.IsWildcardStep(s, iterateArrays));
                string expr = hasWildcard
                    ? $"JSON_EXTRACT(payload, '{path}')"
                    : $"JSON_UNQUOTE(JSON_EXTRACT(payload, '{path}'))";
                return $"    {expr} AS `{k.Key.Replace("`", "``")}`";
            });

            return "SELECT\r\n" + string.Join(",\r\n", cols) + "\r\nFROM my_table;";
        }

        private static string BuildSqliteQuery(
            List<(JsonFieldInfo Field, IReadOnlyList<PathSegment> Segments)> entries,
            bool iterateArrays)
        {
            if (entries.Count == 1 && entries[0].Segments.Any(s => PathAnalysisHelper.IsWildcardStep(s, iterateArrays)))
            {
                var (joins, lastAlias, tail) = BuildSqliteJsonEachChain("payload", entries[0].Segments, iterateArrays);
                string colAlias = QuotePgIdentifier(entries[0].Field.GetPreferredKeyName());
                string selectExpr = tail.Count == 0
                    ? $"{lastAlias}.value"
                    : $"json_extract({lastAlias}.value, '{JsonPathQueryBuilder.BuildSinglePath(tail, iterateArrays, true).Replace("'", "''")}')";

                return $"SELECT {selectExpr} AS {colAlias}\r\nFROM my_table,\r\n    {string.Join(",\r\n    ", joins)};";
            }

            if (entries.Count > 1 && PathAnalysisHelper.TryFindCommonWildcardPrefixLength(
                    entries.Select(e => e.Segments).ToList(), iterateArrays, out int prefixLen))
            {
                var (joins, lastAlias, _) = BuildSqliteJsonEachChain("payload", entries[0].Segments.Take(prefixLen).ToList(), iterateArrays);
                var keyed = PathAnalysisHelper.AssignUniqueKeys(
                    entries.Select(e => (e.Field, (IReadOnlyList<PathSegment>)e.Segments.Skip(prefixLen).ToList())).ToList());

                var cols = keyed.Select(k =>
                {
                    string path = JsonPathQueryBuilder.BuildSinglePath(k.Segments, iterateArrays, true).Replace("'", "''");
                    string expr = k.Segments.Count == 0 ? $"{lastAlias}.value" : $"json_extract({lastAlias}.value, '{path}')";
                    return $"    {expr} AS {QuotePgIdentifier(k.Key)}";
                });

                return "SELECT\r\n" + string.Join(",\r\n", cols) + "\r\nFROM my_table,\r\n    " + string.Join(",\r\n    ", joins) + ";";
            }

            var flatCols = PathAnalysisHelper.AssignUniqueKeys(entries).Select(k =>
            {
                string path = JsonPathQueryBuilder.BuildSinglePath(k.Segments, iterateArrays, true).Replace("'", "''");
                return $"    json_extract(payload, '{path}') AS {QuotePgIdentifier(k.Key)}";
            });

            return "SELECT\r\n" + string.Join(",\r\n", flatCols) + "\r\nFROM my_table;";
        }

        private static (List<string> Joins, string LastAlias, List<PathSegment> Tail) BuildSqliteJsonEachChain(
            string rootExpr,
            IReadOnlyList<PathSegment> segments,
            bool iterateArrays)
        {
            var joins = new List<string>();
            var current = new List<PathSegment>();
            string currentVar = rootExpr;
            int step = 0;

            foreach (var seg in segments)
            {
                if (PathAnalysisHelper.IsWildcardStep(seg, iterateArrays))
                {
                    step++;
                    string alias = step == 1 ? "item" : $"item_{step}";
                    string path = JsonPathQueryBuilder.BuildSinglePath(current, iterateArrays, true).Replace("'", "''");
                    string call = current.Count == 0
                        ? $"json_each({currentVar}) AS {alias}"
                        : $"json_each({currentVar}, '{path}') AS {alias}";
                    joins.Add(call);
                    currentVar = $"{alias}.value";
                    current = [];
                }
                else
                {
                    current.Add(seg);
                }
            }

            string finalAlias = step == 1 ? "item" : $"item_{step}";
            return (joins, finalAlias, current);
        }

        public static string QuotePgIdentifier(string name)
        {
            if (Regex.IsMatch(name, @"^[a-z_][a-z0-9_]*$"))
            {
                return name;
            }
            return "\"" + name.Replace("\"", "\"\"") + "\"";
        }

        private static string QuoteSqlServerIdentifier(string name)
        {
            if (JqQueryBuilder.IsSimpleIdentifier(name))
            {
                return name;
            }
            return "[" + name.Replace("]", "]]") + "]";
        }
    }

    public static class YqQueryBuilder
    {
        public static string BuildCommand(
            string filter,
            string? rawJson,
            bool jsonOutput,
            JqCommandShell shell,
            string inputFileName)
        {
            if (shell == JqCommandShell.FilterOnly)
            {
                return filter;
            }

            string flagPart = jsonOutput ? " -o=json" : string.Empty;
            string fileName = string.IsNullOrWhiteSpace(inputFileName) ? "data.json" : inputFileName.Trim();

            return shell switch
            {
                JqCommandShell.BashFile =>
                    $"yq{flagPart} {JqQueryBuilder.EscapeBashSingleQuoted(filter)} {JqQueryBuilder.EscapeBashFileArg(fileName)}",

                JqCommandShell.WindowsCmdFile =>
                    $"yq{flagPart} {JqQueryBuilder.EscapeCmdDoubleQuoted(filter)} {JqQueryBuilder.EscapeCmdFileArg(fileName)}",

                JqCommandShell.PowerShellFile =>
                    $"yq{flagPart} {JqQueryBuilder.EscapePowerShellSingleQuoted(filter)} {JqQueryBuilder.EscapePowerShellFileArg(fileName)}",

                JqCommandShell.BashInline =>
                    $"printf '%s\\n' {JqQueryBuilder.EscapeBashSingleQuoted(JqQueryBuilder.MinifyJson(rawJson))} | yq{flagPart} {JqQueryBuilder.EscapeBashSingleQuoted(filter)}",

                JqCommandShell.PowerShellInline =>
                    $"{JqQueryBuilder.EscapePowerShellSingleQuoted(JqQueryBuilder.MinifyJson(rawJson))} | yq{flagPart} {JqQueryBuilder.EscapePowerShellSingleQuoted(filter)}",

                _ => filter
            };
        }
    }
}
