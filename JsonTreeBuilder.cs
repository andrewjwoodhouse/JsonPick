using System.Text.Json;

namespace JSONhelper
{
    public static class JsonTreeBuilder
    {
        private const int MaxSchemaScanItems = 500;

        public static List<JsonFieldInfo> BuildExtractableFields(JsonElement root, string? filterText = null)
        {
            var fields = new List<JsonFieldInfo>();
            var seenPaths = new HashSet<string>(StringComparer.Ordinal);

            void AddField(JsonFieldInfo info)
            {
                if (seenPaths.Add(info.ExactJqPath))
                {
                    fields.Add(info);
                }
            }

            switch (root.ValueKind)
            {
                case JsonValueKind.Object:
                    CollectFromObjects([root], [], AddField);
                    break;

                case JsonValueKind.Array:
                    CollectFromArrays([root], "(root items)", [], AddField);
                    break;

                default:
                    AddField(CreateFieldInfo(
                        segments: [],
                        displayName: "$ (root)",
                        summary: SummarizeValue(root),
                        valueKind: root.ValueKind));
                    break;
            }

            string normalizedFilter = filterText?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(normalizedFilter))
            {
                return fields;
            }

            return fields.Where(f =>
                f.DisplayName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase) ||
                f.ExactJqPath.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase) ||
                f.WildcardJqPath.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase) ||
                f.ValueSummary.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private static void CollectFromObjects(
            List<JsonElement> objects,
            List<PathSegment> baseSegments,
            Action<JsonFieldInfo> addField)
        {
            var propertyOrder = new List<string>();
            var propertyValues = new Dictionary<string, List<JsonElement>>(StringComparer.Ordinal);

            int scanned = 0;
            foreach (var obj in objects)
            {
                if (obj.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                foreach (var prop in obj.EnumerateObject())
                {
                    if (!propertyValues.TryGetValue(prop.Name, out var list))
                    {
                        list = [];
                        propertyValues[prop.Name] = list;
                        propertyOrder.Add(prop.Name);
                    }
                    list.Add(prop.Value);
                }

                if (++scanned >= MaxSchemaScanItems)
                {
                    break;
                }
            }

            foreach (string propName in propertyOrder)
            {
                var values = propertyValues[propName];
                var propSegments = new List<PathSegment>(baseSegments.Count + 1);
                propSegments.AddRange(baseSegments);
                propSegments.Add(PathSegment.Property(propName));

                bool hasArray = values.Any(v => v.ValueKind == JsonValueKind.Array);
                bool hasObject = values.Any(v => v.ValueKind == JsonValueKind.Object);

                if (hasArray)
                {
                    CollectFromArrays(values, propName, propSegments, addField);
                }

                if (hasObject)
                {
                    var objValues = values.Where(v => v.ValueKind == JsonValueKind.Object).ToList();
                    addField(CreateFieldInfo(
                        segments: propSegments,
                        displayName: propName,
                        summary: SummarizeValues(objValues),
                        valueKind: JsonValueKind.Object));
                    CollectFromObjects(objValues, propSegments, addField);
                }

                if (!hasArray && !hasObject)
                {
                    var kind = values.FirstOrDefault(v => v.ValueKind != JsonValueKind.Null).ValueKind;
                    if (kind == JsonValueKind.Undefined)
                    {
                        kind = JsonValueKind.Null;
                    }

                    addField(CreateFieldInfo(
                        segments: propSegments,
                        displayName: propName,
                        summary: SummarizeValues(values),
                        valueKind: kind));
                }
            }
        }

        private static void CollectFromArrays(
            List<JsonElement> arrays,
            string displayName,
            List<PathSegment> arraySegments,
            Action<JsonFieldInfo> addField)
        {
            var allItems = new List<JsonElement>();
            int totalItemCount = 0;

            foreach (var arr in arrays)
            {
                if (arr.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                totalItemCount += arr.GetArrayLength();
                foreach (var item in arr.EnumerateArray())
                {
                    if (allItems.Count < MaxSchemaScanItems)
                    {
                        allItems.Add(item);
                    }
                }
            }

            var wildcardSegments = new List<PathSegment>(arraySegments.Count + 1);
            wildcardSegments.AddRange(arraySegments);
            wildcardSegments.Add(PathSegment.Wildcard());

            string itemLabel = totalItemCount == 1 ? "1 item" : $"{totalItemCount} items";
            string itemsPreview = allItems.Count == 0
                ? "(empty array)"
                : $"({itemLabel}) {SummarizeValueList(allItems)}";

            var itemKind = allItems.Count > 0 ? allItems[0].ValueKind : JsonValueKind.Undefined;

            addField(CreateFieldInfo(
                segments: wildcardSegments,
                displayName: displayName,
                summary: itemsPreview,
                valueKind: itemKind));

            if (allItems.Any(i => i.ValueKind == JsonValueKind.Object))
            {
                var objectItems = allItems.Where(i => i.ValueKind == JsonValueKind.Object).ToList();
                CollectFromObjects(objectItems, wildcardSegments, addField);
            }

            if (allItems.Any(i => i.ValueKind == JsonValueKind.Array))
            {
                var nestedArrays = allItems.Where(i => i.ValueKind == JsonValueKind.Array).ToList();
                CollectFromArrays(nestedArrays, $"{displayName} (items)", wildcardSegments, addField);
            }
        }

        public static (TreeNode RootNode, int FieldCount) BuildTree(JsonElement root, string? filterText = null)
        {
            string normalizedFilter = filterText?.Trim() ?? string.Empty;
            int totalFields = 0;

            var rootNode = BuildNode(
                element: root,
                displayName: "$ (root)",
                segments: [],
                countAction: () => totalFields++);

            if (!string.IsNullOrEmpty(normalizedFilter))
            {
                var filtered = FilterNode(rootNode, normalizedFilter);
                return (filtered ?? CreateEmptyFilterNode(normalizedFilter), totalFields);
            }

            return (rootNode, totalFields);
        }

        private static TreeNode BuildNode(
            JsonElement element,
            string displayName,
            List<PathSegment> segments,
            Action countAction)
        {
            countAction();

            string summary = SummarizeValue(element);
            var fieldInfo = CreateFieldInfo(segments, displayName, summary, element.ValueKind);

            string nodeLabel = element.ValueKind switch
            {
                JsonValueKind.Object => $"{displayName}  {summary}",
                JsonValueKind.Array => $"{displayName}  {summary}",
                _ => $"{displayName}: {summary}"
            };

            var node = new TreeNode(nodeLabel)
            {
                Tag = fieldInfo,
                ToolTipText = fieldInfo.ExactJqPath == fieldInfo.WildcardJqPath
                    ? $"jq: {fieldInfo.ExactJqPath}"
                    : $"jq: {fieldInfo.ExactJqPath}  (all items: {fieldInfo.WildcardJqPath})"
            };

            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var prop in element.EnumerateObject())
                    {
                        var childSegments = new List<PathSegment>(segments.Count + 1);
                        childSegments.AddRange(segments);
                        childSegments.Add(PathSegment.Property(prop.Name));

                        node.Nodes.Add(BuildNode(prop.Value, prop.Name, childSegments, countAction));
                    }
                    break;

                case JsonValueKind.Array:
                    int count = element.GetArrayLength();
                    if (count > 0)
                    {
                        node.Nodes.Add(BuildWildcardArrayNode(element, displayName, segments));
                    }

                    int index = 0;
                    foreach (var item in element.EnumerateArray())
                    {
                        var childSegments = new List<PathSegment>(segments.Count + 1);
                        childSegments.AddRange(segments);
                        childSegments.Add(PathSegment.Index(index));

                        node.Nodes.Add(BuildNode(item, $"[{index}]", childSegments, countAction));
                        index++;
                    }
                    break;
            }

            return node;
        }

        private static TreeNode BuildWildcardArrayNode(
            JsonElement arrayElement,
            string parentDisplayName,
            List<PathSegment> parentSegments)
        {
            int count = arrayElement.GetArrayLength();
            var items = new List<JsonElement>(Math.Min(count, MaxSchemaScanItems));
            foreach (var item in arrayElement.EnumerateArray())
            {
                if (items.Count >= MaxSchemaScanItems)
                {
                    break;
                }
                items.Add(item);
            }

            var wildcardSegments = new List<PathSegment>(parentSegments.Count + 1);
            wildcardSegments.AddRange(parentSegments);
            wildcardSegments.Add(PathSegment.Wildcard());

            string itemLabel = count == 1 ? "all 1 item" : $"all {count} items";
            string preview = SummarizeValueList(items);
            var firstKind = items.Count > 0 ? items[0].ValueKind : JsonValueKind.Undefined;
            var fieldInfo = CreateFieldInfo(wildcardSegments, $"{parentDisplayName}[*]", $"({itemLabel}) {preview}", firstKind);

            var wildcardNode = new TreeNode($"[*]  ({itemLabel}): {preview}")
            {
                Tag = fieldInfo,
                ForeColor = Color.FromArgb(0, 78, 152),
                ToolTipText = $"Extract all items -> jq: {fieldInfo.ExactJqPath}"
            };

            // Add merged schema child nodes for objects inside this array
            var objectItems = items.Where(i => i.ValueKind == JsonValueKind.Object).ToList();
            if (objectItems.Count > 0)
            {
                AddWildcardObjectChildren(wildcardNode, objectItems, wildcardSegments);
            }

            var nestedArrays = items.Where(i => i.ValueKind == JsonValueKind.Array).ToList();
            if (nestedArrays.Count > 0)
            {
                AddWildcardNestedArrayChild(wildcardNode, nestedArrays, wildcardSegments);
            }

            return wildcardNode;
        }

        private static void AddWildcardObjectChildren(
            TreeNode parentNode,
            List<JsonElement> objects,
            List<PathSegment> baseSegments)
        {
            var propertyOrder = new List<string>();
            var propertyValues = new Dictionary<string, List<JsonElement>>(StringComparer.Ordinal);

            foreach (var obj in objects)
            {
                foreach (var prop in obj.EnumerateObject())
                {
                    if (!propertyValues.TryGetValue(prop.Name, out var list))
                    {
                        list = [];
                        propertyValues[prop.Name] = list;
                        propertyOrder.Add(prop.Name);
                    }
                    list.Add(prop.Value);
                }
            }

            foreach (string propName in propertyOrder)
            {
                var values = propertyValues[propName];
                var childSegments = new List<PathSegment>(baseSegments.Count + 1);
                childSegments.AddRange(baseSegments);
                childSegments.Add(PathSegment.Property(propName));

                bool hasArray = values.Any(v => v.ValueKind == JsonValueKind.Array);
                bool hasObject = values.Any(v => v.ValueKind == JsonValueKind.Object);
                var kind = hasArray
                    ? JsonValueKind.Array
                    : hasObject
                        ? JsonValueKind.Object
                        : values[0].ValueKind;

                string summary = SummarizeValues(values);
                var info = CreateFieldInfo(childSegments, propName, summary, kind);

                var childNode = new TreeNode($"{propName}: {summary}")
                {
                    Tag = info,
                    ForeColor = Color.FromArgb(0, 78, 152),
                    ToolTipText = $"jq: {info.ExactJqPath}"
                };

                if (hasObject)
                {
                    var objValues = values.Where(v => v.ValueKind == JsonValueKind.Object).ToList();
                    AddWildcardObjectChildren(childNode, objValues, childSegments);
                }

                if (hasArray)
                {
                    var arrValues = values.Where(v => v.ValueKind == JsonValueKind.Array).ToList();
                    AddWildcardNestedArrayChild(childNode, arrValues, childSegments);
                }

                parentNode.Nodes.Add(childNode);
            }
        }

        private static void AddWildcardNestedArrayChild(
            TreeNode parentNode,
            List<JsonElement> arrays,
            List<PathSegment> baseSegments)
        {
            var allItems = new List<JsonElement>();
            int totalCount = 0;

            foreach (var arr in arrays)
            {
                totalCount += arr.GetArrayLength();
                foreach (var item in arr.EnumerateArray())
                {
                    if (allItems.Count < MaxSchemaScanItems)
                    {
                        allItems.Add(item);
                    }
                }
            }

            if (totalCount == 0)
            {
                return;
            }

            var wildcardSegments = new List<PathSegment>(baseSegments.Count + 1);
            wildcardSegments.AddRange(baseSegments);
            wildcardSegments.Add(PathSegment.Wildcard());

            string itemLabel = totalCount == 1 ? "all 1 item" : $"all {totalCount} items";
            string preview = SummarizeValueList(allItems);
            var kind = allItems.Count > 0 ? allItems[0].ValueKind : JsonValueKind.Undefined;
            var info = CreateFieldInfo(wildcardSegments, "[*]", $"({itemLabel}) {preview}", kind);

            var nestedNode = new TreeNode($"[*]  ({itemLabel}): {preview}")
            {
                Tag = info,
                ForeColor = Color.FromArgb(0, 78, 152),
                ToolTipText = $"jq: {info.ExactJqPath}"
            };

            var objectItems = allItems.Where(i => i.ValueKind == JsonValueKind.Object).ToList();
            if (objectItems.Count > 0)
            {
                AddWildcardObjectChildren(nestedNode, objectItems, wildcardSegments);
            }

            parentNode.Nodes.Add(nestedNode);
        }

        private static JsonFieldInfo CreateFieldInfo(
            IReadOnlyList<PathSegment> segments,
            string displayName,
            string summary,
            JsonValueKind valueKind)
        {
            var segmentSnapshot = segments.ToArray();
            string exactPath = JqQueryBuilder.BuildPath(segmentSnapshot, iterateArrays: false);

            bool unwrapTrailingArray = valueKind == JsonValueKind.Array &&
                                       (segmentSnapshot.Length == 0 || !segmentSnapshot[^1].IsArrayWildcard);

            string wildcardPath;
            if (unwrapTrailingArray)
            {
                var expanded = new PathSegment[segmentSnapshot.Length + 1];
                Array.Copy(segmentSnapshot, expanded, segmentSnapshot.Length);
                expanded[^1] = PathSegment.Wildcard();
                wildcardPath = JqQueryBuilder.BuildPath(expanded, iterateArrays: true);
            }
            else
            {
                wildcardPath = JqQueryBuilder.BuildPath(segmentSnapshot, iterateArrays: true);
            }

            return new JsonFieldInfo
            {
                Segments = segmentSnapshot,
                DisplayName = displayName,
                ValueSummary = summary,
                ValueKind = valueKind,
                ExactJqPath = exactPath,
                WildcardJqPath = wildcardPath
            };
        }

        private static TreeNode? FilterNode(TreeNode source, string filter)
        {
            var info = source.Tag as JsonFieldInfo;
            bool selfMatches =
                source.Text.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                (info is not null &&
                 (info.ExactJqPath.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                  info.WildcardJqPath.Contains(filter, StringComparison.OrdinalIgnoreCase)));

            var matchingChildren = new List<TreeNode>();
            foreach (TreeNode child in source.Nodes)
            {
                var filteredChild = FilterNode(child, filter);
                if (filteredChild is not null)
                {
                    matchingChildren.Add(filteredChild);
                }
            }

            if (!selfMatches && matchingChildren.Count == 0)
            {
                return null;
            }

            var clone = new TreeNode(source.Text)
            {
                Tag = source.Tag,
                ToolTipText = source.ToolTipText,
                ForeColor = source.ForeColor
            };

            foreach (var child in matchingChildren)
            {
                clone.Nodes.Add(child);
            }

            return clone;
        }

        private static TreeNode CreateEmptyFilterNode(string filter)
        {
            return new TreeNode($"No fields matching \"{filter}\"")
            {
                Tag = null,
                ForeColor = Color.Gray
            };
        }

        private static string SummarizeValues(List<JsonElement> values)
        {
            if (values.Count == 0)
            {
                return string.Empty;
            }

            if (values.Count == 1)
            {
                return SummarizeValue(values[0]);
            }

            return $"({values.Count} values) {SummarizeValueList(values)}";
        }

        private static string SummarizeValueList(List<JsonElement> values)
        {
            const int maxSamples = 3;
            var samples = new List<string>(Math.Min(values.Count, maxSamples));
            for (int i = 0; i < values.Count && i < maxSamples; i++)
            {
                samples.Add(SummarizeValue(values[i], maxStringLen: 24));
            }

            string joined = string.Join(", ", samples);
            if (values.Count > maxSamples)
            {
                joined += $", +{values.Count - maxSamples} more";
            }

            return joined;
        }

        private static string SummarizeValue(JsonElement element, int maxStringLen = 60)
        {
            return element.ValueKind switch
            {
                JsonValueKind.Object => $"{{ {CountProperties(element)} {(CountProperties(element) == 1 ? "key" : "keys")} }}",
                JsonValueKind.Array => $"[ {element.GetArrayLength()} {(element.GetArrayLength() == 1 ? "item" : "items")} ]",
                JsonValueKind.String => Truncate($"\"{element.GetString()}\"", maxStringLen),
                JsonValueKind.Number => element.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                JsonValueKind.Null => "null",
                _ => element.GetRawText()
            };
        }

        private static int CountProperties(JsonElement obj)
        {
            int count = 0;
            foreach (var _ in obj.EnumerateObject())
            {
                count++;
            }
            return count;
        }

        private static string Truncate(string text, int maxLength)
        {
            if (text.Length <= maxLength)
            {
                return text;
            }
            return text[..(maxLength - 3)] + "...\"";
        }
    }
}
