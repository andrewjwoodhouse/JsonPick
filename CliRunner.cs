using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace JSONhelper
{
    public sealed class CliLaunchResult
    {
        public bool ShouldLaunchGui { get; init; }
        public string? InitialJson { get; init; }
        public string? InitialFileName { get; init; }
        public int ExitCode { get; init; }
    }

    public static class CliRunner
    {
        private const int AttachParentProcess = -1;
        private const int StdInputHandle = -10;
        private const int StdOutputHandle = -11;
        private const int StdErrorHandle = -12;
        private const uint FileTypeDisk = 0x0001;
        private const uint FileTypeChar = 0x0002;
        private const uint FileTypePipe = 0x0003;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetStdHandle(int nStdHandle, IntPtr hHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint GetFileType(IntPtr hFile);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFile(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        public static CliLaunchResult Run(string[] args)
        {
            // No arguments -> standard GUI launch
            if (args.Length == 0)
            {
                return new CliLaunchResult { ShouldLaunchGui = true };
            }

            // Single positional existing file path (e.g. Windows drag-and-drop / Open With) -> open in GUI
            if (args.Length == 1 && !args[0].StartsWith('-') && File.Exists(args[0]))
            {
                try
                {
                    return new CliLaunchResult
                    {
                        ShouldLaunchGui = true,
                        InitialJson = File.ReadAllText(args[0]),
                        InitialFileName = Path.GetFileName(args[0])
                    };
                }
                catch
                {
                    // Fall through to CLI error handling if unreadable
                }
            }

            // Quick scan for --gui before attaching console
            bool launchGui = args.Any(a => a.Equals("--gui", StringComparison.OrdinalIgnoreCase));
            bool stdinRedirected = false;
            if (!launchGui)
            {
                stdinRedirected = EnsureConsoleAttached();
            }

            try
            {
                return ExecuteCli(args, launchGui, stdinRedirected);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
                Console.Error.Flush();
                return new CliLaunchResult { ExitCode = 1 };
            }
            finally
            {
                Console.Out.Flush();
                Console.Error.Flush();
            }
        }

        private static bool IsHandleRedirectedToFileOrPipe(int stdHandleId, out IntPtr handle, out bool isConsole)
        {
            handle = GetStdHandle(stdHandleId);
            isConsole = false;
            if (handle == IntPtr.Zero || handle == new IntPtr(-1))
            {
                return false;
            }

            uint fileType = GetFileType(handle) & 0x7FFF;
            isConsole = fileType == FileTypeChar;
            return fileType is FileTypeDisk or FileTypePipe;
        }

        private static bool EnsureConsoleAttached()
        {
            // Inspect raw Win32 handles BEFORE touching System.Console so .NET does not cache
            // invalid/null handles (Console.IsOutputRedirected returns true when handle == 0 in WinExe).
            bool inRedir = IsHandleRedirectedToFileOrPipe(StdInputHandle, out IntPtr savedIn, out bool inConsole);
            bool outRedir = IsHandleRedirectedToFileOrPipe(StdOutputHandle, out IntPtr savedOut, out bool outConsole);
            bool errRedir = IsHandleRedirectedToFileOrPipe(StdErrorHandle, out IntPtr savedErr, out bool errConsole);

            bool needsConsole = (!inRedir && !inConsole) || (!outRedir && !outConsole) || (!errRedir && !errConsole);
            bool attached = false;

            if (needsConsole)
            {
                attached = AttachConsole(AttachParentProcess);
                if (attached)
                {
                    // Restore any handle that was already redirected to a file or pipe
                    if (inRedir) _ = SetStdHandle(StdInputHandle, savedIn);
                    if (outRedir) _ = SetStdHandle(StdOutputHandle, savedOut);
                    if (errRedir) _ = SetStdHandle(StdErrorHandle, savedErr);

                    // Ensure CONOUT$ is explicitly bound if STD_OUTPUT/STD_ERROR stayed null after AttachConsole
                    if (!outRedir || !errRedir)
                    {
                        IntPtr curOut = GetStdHandle(StdOutputHandle);
                        IntPtr curErr = GetStdHandle(StdErrorHandle);
                        bool badOut = !outRedir && (curOut == IntPtr.Zero || curOut == new IntPtr(-1));
                        bool badErr = !errRedir && (curErr == IntPtr.Zero || curErr == new IntPtr(-1));
                        if (badOut || badErr)
                        {
                            IntPtr conOut = CreateFile("CONOUT$", 0xC0000000u, 3u, IntPtr.Zero, 3u, 0u, IntPtr.Zero);
                            if (conOut != IntPtr.Zero && conOut != new IntPtr(-1))
                            {
                                if (badOut) _ = SetStdHandle(StdOutputHandle, conOut);
                                if (badErr) _ = SetStdHandle(StdErrorHandle, conOut);
                            }
                        }
                    }
                }
            }

            var utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            try
            {
                Console.OutputEncoding = utf8NoBom;
            }
            catch
            {
                // Ignore if console handle doesn't support changing encoding
            }

            if (attached)
            {
                try
                {
                    var encoding = Console.OutputEncoding;
                    Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), encoding) { AutoFlush = true });
                    Console.SetError(new StreamWriter(Console.OpenStandardError(), encoding) { AutoFlush = true });
                }
                catch
                {
                    // Keep default streams if rebinding fails
                }
            }

            return inRedir;
        }

        private static CliLaunchResult ExecuteCli(string[] args, bool launchGui, bool stdinRedirected)
        {
            string? inputFile = null;
            string? inlineJson = null;
            string? fileNameOverride = null;
            bool listFields = false;
            bool showHelp = false;
            bool iterateArrays = false;
            bool rawOutput = false;
            bool compactOutput = false;
            bool safeAccess = false;
            bool yqJsonOut = false;

            var requestedFields = new List<string>();
            OutputTarget target = OutputTarget.Jq;
            string outputMode = "code"; // code | expr | preview | all
            JqMultiSelectMode multiMode = JqMultiSelectMode.Comma;
            JqCommandShell shell = JqCommandShell.BashFile;
            PythonOutputFormat pythonFormat = PythonOutputFormat.ScriptFromFile;
            CodeOutputFormat codeFormat = CodeOutputFormat.ScriptFromFile;
            JsonPathTarget jsonPathTarget = JsonPathTarget.Standard;
            JmesPathTarget jmesPathTarget = JmesPathTarget.AwsCli;
            SqlDialect sqlDialect = SqlDialect.PostgreSql;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                string NextValue(string flag)
                {
                    if (i + 1 >= args.Length)
                    {
                        throw new ArgumentException($"Missing value for {flag}.");
                    }
                    return args[++i];
                }

                switch (arg.ToLowerInvariant())
                {
                    case "-h":
                    case "--help":
                    case "/?":
                        showHelp = true;
                        break;

                    case "--gui":
                        launchGui = true;
                        break;

                    case "-i":
                    case "--input":
                        inputFile = NextValue(arg);
                        break;

                    case "-j":
                    case "--json":
                        inlineJson = NextValue(arg);
                        break;

                    case "--file-name":
                        fileNameOverride = NextValue(arg);
                        break;

                    case "-l":
                    case "--list-fields":
                    case "--list":
                        listFields = true;
                        break;

                    case "-f":
                    case "--field":
                        requestedFields.Add(NextValue(arg));
                        break;

                    case "-a":
                    case "--all-items":
                        iterateArrays = true;
                        break;

                    case "-t":
                    case "--target":
                        target = ParseTarget(NextValue(arg));
                        break;

                    case "-m":
                    case "--mode":
                        outputMode = ParseOutputMode(NextValue(arg));
                        break;

                    case "--multi":
                        multiMode = ParseMultiMode(NextValue(arg));
                        break;

                    case "-r":
                    case "--raw":
                        rawOutput = true;
                        break;

                    case "-c":
                    case "--compact":
                        compactOutput = true;
                        break;

                    case "--safe":
                        safeAccess = true;
                        break;

                    case "--json-out":
                        yqJsonOut = true;
                        break;

                    case "--shell":
                        shell = ParseShell(NextValue(arg));
                        break;

                    case "--format":
                        string fmtVal = NextValue(arg);
                        pythonFormat = ParsePythonFormat(fmtVal);
                        codeFormat = ParseCodeFormat(fmtVal);
                        break;

                    case "--jsonpath-target":
                        jsonPathTarget = ParseJsonPathTarget(NextValue(arg));
                        break;

                    case "--jmespath-target":
                        jmesPathTarget = ParseJmesPathTarget(NextValue(arg));
                        break;

                    case "--dialect":
                        sqlDialect = ParseSqlDialect(NextValue(arg));
                        break;

                    default:
                        if (!arg.StartsWith('-') && inputFile is null && File.Exists(arg))
                        {
                            inputFile = arg;
                        }
                        else
                        {
                            Console.Error.WriteLine($"Unknown argument: {arg}");
                            Console.Error.WriteLine("Run with --help to see available options.");
                            return new CliLaunchResult { ExitCode = 2 };
                        }
                        break;
                }
            }

            if (showHelp)
            {
                PrintHelp();
                return new CliLaunchResult { ExitCode = 0 };
            }

            // Read raw JSON from --json, --input, or piped stdin
            string? rawJson = null;
            if (inlineJson is not null)
            {
                rawJson = inlineJson;
            }
            else if (inputFile is not null)
            {
                if (!File.Exists(inputFile))
                {
                    Console.Error.WriteLine($"Error: File not found: {inputFile}");
                    return new CliLaunchResult { ExitCode = 1 };
                }
                rawJson = File.ReadAllText(inputFile);
            }
            else if (stdinRedirected)
            {
                rawJson = Console.In.ReadToEnd();
            }

            string effectiveFileName = !string.IsNullOrWhiteSpace(fileNameOverride)
                ? fileNameOverride
                : !string.IsNullOrWhiteSpace(inputFile)
                    ? Path.GetFileName(inputFile)
                    : "data.json";

            if (launchGui)
            {
                return new CliLaunchResult
                {
                    ShouldLaunchGui = true,
                    InitialJson = rawJson,
                    InitialFileName = effectiveFileName
                };
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                Console.Error.WriteLine("Error: No JSON input provided. Use --input <file>, --json <string>, or pipe JSON via stdin.");
                Console.Error.WriteLine("Run with --help for usage examples.");
                return new CliLaunchResult { ExitCode = 2 };
            }

            using JsonDocument doc = ParseJson(rawJson);
            var extractableFields = JsonTreeBuilder.BuildExtractableFields(doc.RootElement, filterText: null);
            var (treeRoot, _) = JsonTreeBuilder.BuildTree(doc.RootElement, filterText: null);

            if (listFields)
            {
                PrintFieldList(extractableFields);
                return new CliLaunchResult { ExitCode = 0 };
            }

            var allTreeFields = new List<JsonFieldInfo>();
            CollectTreeFields(treeRoot, allTreeFields);

            var selectedFields = new List<JsonFieldInfo>();
            if (requestedFields.Count == 0)
            {
                // Default to root if no --field specified
                if (allTreeFields.Count > 0)
                {
                    selectedFields.Add(allTreeFields[0]);
                }
            }
            else
            {
                foreach (string query in requestedFields)
                {
                    if (!TryResolveField(query, extractableFields, allTreeFields, out var resolved, out var ambiguousMatches))
                    {
                        if (ambiguousMatches is { Count: > 1 })
                        {
                            Console.Error.WriteLine($"Error: Field '{query}' is ambiguous. Matching paths:");
                            foreach (var m in ambiguousMatches)
                            {
                                Console.Error.WriteLine($"  {m.ExactJqPath}  ({m.ValueSummary})");
                            }
                            Console.Error.WriteLine("Specify the full path with --field (e.g., --field " + ambiguousMatches[0].ExactJqPath + ").");
                        }
                        else
                        {
                            Console.Error.WriteLine($"Error: Field '{query}' was not found in the JSON.");
                            Console.Error.WriteLine("Run with --list-fields to see all available fields.");
                        }
                        return new CliLaunchResult { ExitCode = 1 };
                    }
                    selectedFields.Add(resolved!);
                }
            }

            var (exprText, codeText) = GenerateTargetOutput(
                target,
                selectedFields,
                rawJson,
                iterateArrays,
                multiMode,
                rawOutput,
                compactOutput,
                safeAccess,
                yqJsonOut,
                shell,
                pythonFormat,
                codeFormat,
                jsonPathTarget,
                jmesPathTarget,
                sqlDialect,
                effectiveFileName);

            var previewOpts = new JqGenerationOptions(rawOutput, compactOutput, iterateArrays, shell, multiMode, effectiveFileName);
            string previewText = JqQueryBuilder.EvaluatePreview(doc.RootElement, selectedFields, previewOpts);

            switch (outputMode)
            {
                case "expr":
                    Console.WriteLine(exprText);
                    break;
                case "preview":
                    Console.WriteLine(previewText);
                    break;
                case "all":
                    Console.WriteLine("# Expression");
                    Console.WriteLine(exprText);
                    Console.WriteLine();
                    Console.WriteLine($"# {target}");
                    Console.WriteLine(codeText);
                    Console.WriteLine();
                    Console.WriteLine("# Preview");
                    Console.WriteLine(previewText);
                    break;
                default:
                    Console.WriteLine(codeText);
                    break;
            }

            return new CliLaunchResult { ExitCode = 0 };
        }

        private static (string Expression, string Code) GenerateTargetOutput(
            OutputTarget target,
            IReadOnlyList<JsonFieldInfo> selectedFields,
            string rawJson,
            bool iterateArrays,
            JqMultiSelectMode multiMode,
            bool rawOutput,
            bool compactOutput,
            bool safeAccess,
            bool yqJsonOut,
            JqCommandShell shell,
            PythonOutputFormat pythonFormat,
            CodeOutputFormat codeFormat,
            JsonPathTarget jsonPathTarget,
            JmesPathTarget jmesPathTarget,
            SqlDialect sqlDialect,
            string fileName)
        {
            return target switch
            {
                OutputTarget.Jq => (
                    JqQueryBuilder.BuildFilter(selectedFields, iterateArrays, multiMode),
                    JqQueryBuilder.BuildCommand(
                        JqQueryBuilder.BuildFilter(selectedFields, iterateArrays, multiMode),
                        rawJson,
                        new JqGenerationOptions(rawOutput, compactOutput, iterateArrays, shell, multiMode, fileName))
                ),
                OutputTarget.Python => (
                    PythonQueryBuilder.BuildExpression(selectedFields, safeAccess, iterateArrays, multiMode),
                    PythonQueryBuilder.BuildCode(
                        selectedFields,
                        rawJson,
                        new PythonGenerationOptions(safeAccess, iterateArrays, pythonFormat, multiMode, fileName))
                ),
                OutputTarget.PowerShell => (
                    PowerShellQueryBuilder.BuildExpression(selectedFields, iterateArrays, multiMode),
                    PowerShellQueryBuilder.BuildCode(selectedFields, rawJson, iterateArrays, multiMode, codeFormat, fileName)
                ),
                OutputTarget.JsonPath => (
                    JsonPathQueryBuilder.BuildPath(selectedFields, iterateArrays),
                    JsonPathQueryBuilder.BuildUsage(selectedFields, iterateArrays, jsonPathTarget)
                ),
                OutputTarget.JmesPath => (
                    JmesPathQueryBuilder.BuildExpression(selectedFields, iterateArrays, multiMode),
                    JmesPathQueryBuilder.BuildCommand(selectedFields, iterateArrays, multiMode, jmesPathTarget)
                ),
                OutputTarget.JavaScript => (
                    JavaScriptQueryBuilder.BuildExpression(selectedFields, safeAccess, iterateArrays, multiMode),
                    JavaScriptQueryBuilder.BuildCode(selectedFields, rawJson, safeAccess, iterateArrays, multiMode, codeFormat, fileName)
                ),
                OutputTarget.CSharp => (
                    CSharpQueryBuilder.BuildExpression(selectedFields, safeAccess, iterateArrays, multiMode),
                    CSharpQueryBuilder.BuildCode(selectedFields, rawJson, safeAccess, iterateArrays, multiMode, codeFormat, fileName)
                ),
                OutputTarget.Sql => (
                    SqlQueryBuilder.BuildExpression(selectedFields, iterateArrays, sqlDialect),
                    SqlQueryBuilder.BuildQuery(selectedFields, iterateArrays, sqlDialect)
                ),
                OutputTarget.Go => (
                    GoGjsonQueryBuilder.BuildPath(selectedFields, iterateArrays),
                    GoGjsonQueryBuilder.BuildCode(selectedFields, rawJson, iterateArrays, codeFormat, fileName)
                ),
                OutputTarget.Yq => (
                    JqQueryBuilder.BuildFilter(selectedFields, iterateArrays, multiMode),
                    YqQueryBuilder.BuildCommand(
                        JqQueryBuilder.BuildFilter(selectedFields, iterateArrays, multiMode),
                        rawJson,
                        yqJsonOut,
                        shell,
                        fileName)
                ),
                _ => (".", ".")
            };
        }

        private static bool TryResolveField(
            string query,
            List<JsonFieldInfo> extractableFields,
            List<JsonFieldInfo> allTreeFields,
            out JsonFieldInfo? resolved,
            out List<JsonFieldInfo>? ambiguousMatches)
        {
            resolved = null;
            ambiguousMatches = null;
            string q = query.Trim();
            if (string.IsNullOrEmpty(q))
            {
                return false;
            }

            bool isExplicitPath = q.StartsWith('.') || q.Contains('[');
            string normalizedPath = q.StartsWith('.') ? q : "." + q;

            // 1. Exact path match in extractable fields (prefer wildcard value extraction)
            resolved = extractableFields.FirstOrDefault(f =>
                string.Equals(f.ExactJqPath, q, StringComparison.Ordinal) ||
                string.Equals(f.ExactJqPath, normalizedPath, StringComparison.Ordinal));
            if (resolved is not null)
            {
                return true;
            }

            // 2. When user passed an explicit path (e.g. .name or .users[0].id), match exact tree node
            if (isExplicitPath)
            {
                resolved = allTreeFields.FirstOrDefault(f =>
                    string.Equals(f.ExactJqPath, q, StringComparison.Ordinal) ||
                    string.Equals(f.ExactJqPath, normalizedPath, StringComparison.Ordinal))
                    ?? allTreeFields.FirstOrDefault(f =>
                        string.Equals(f.ExactJqPath, normalizedPath, StringComparison.OrdinalIgnoreCase));
                if (resolved is not null)
                {
                    return true;
                }
            }

            // 3. Case-insensitive path match in extractable fields
            resolved = extractableFields.FirstOrDefault(f =>
                string.Equals(f.ExactJqPath, normalizedPath, StringComparison.OrdinalIgnoreCase));
            if (resolved is not null)
            {
                return true;
            }

            // 4. Match by DisplayName in extractable fields (e.g. -f name or -f first-name)
            var byName = extractableFields.Where(f =>
                string.Equals(f.DisplayName, q, StringComparison.Ordinal)).ToList();
            if (byName.Count == 0)
            {
                byName = extractableFields.Where(f =>
                    string.Equals(f.DisplayName, q, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            if (byName.Count == 1)
            {
                resolved = byName[0];
                return true;
            }

            if (byName.Count > 1)
            {
                // If one match is directly at the root object (e.g. .name or .name[]), prefer it
                var rootLevel = byName.Where(f =>
                    f.Segments.Count == 1 ||
                    (f.Segments.Count == 2 && f.Segments[0].IsProperty && f.Segments[1].IsArrayWildcard)).ToList();
                if (rootLevel.Count == 1)
                {
                    resolved = rootLevel[0];
                    return true;
                }

                ambiguousMatches = byName;
                return false;
            }

            // 5. Dotted suffix match (e.g. -f organization.name or -f users.email)
            var suffixMatches = extractableFields.Where(f =>
                BuildSimpleDottedPath(f.Segments).Equals(q, StringComparison.OrdinalIgnoreCase) ||
                BuildSimpleDottedPath(f.Segments).EndsWith("." + q, StringComparison.OrdinalIgnoreCase)).ToList();

            if (suffixMatches.Count == 1)
            {
                resolved = suffixMatches[0];
                return true;
            }

            if (suffixMatches.Count > 1)
            {
                ambiguousMatches = suffixMatches;
                return false;
            }

            // 6. Fallback: exact path match in full tree
            resolved = allTreeFields.FirstOrDefault(f =>
                string.Equals(f.ExactJqPath, normalizedPath, StringComparison.OrdinalIgnoreCase));
            return resolved is not null;
        }

        private static string BuildSimpleDottedPath(IReadOnlyList<PathSegment> segments)
        {
            return string.Join(".", segments.Where(s => s.IsProperty).Select(s => s.PropertyName!));
        }

        private static JsonDocument ParseJson(string rawJson)
        {
            return JsonDocument.Parse(rawJson, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });
        }

        private static void CollectTreeFields(TreeNode node, List<JsonFieldInfo> list)
        {
            if (node.Tag is JsonFieldInfo info)
            {
                list.Add(info);
            }
            foreach (TreeNode child in node.Nodes)
            {
                CollectTreeFields(child, list);
            }
        }

        private static void PrintFieldList(List<JsonFieldInfo> fields)
        {
            if (fields.Count == 0)
            {
                Console.WriteLine("(no fields found)");
                return;
            }

            int nameCol = Math.Max("FIELD".Length, fields.Max(f => f.DisplayName.Length)) + 2;
            int pathCol = Math.Max("PATH".Length, fields.Max(f => f.ExactJqPath.Length)) + 2;

            Console.WriteLine($"{"FIELD".PadRight(nameCol)}{"PATH".PadRight(pathCol)}VALUE(S)");
            Console.WriteLine(new string('-', Math.Min(100, nameCol + pathCol + 24)));
            foreach (var f in fields)
            {
                Console.WriteLine($"{f.DisplayName.PadRight(nameCol)}{f.ExactJqPath.PadRight(pathCol)}{f.ValueSummary}");
            }
        }

        private static OutputTarget ParseTarget(string value) => value.Trim().ToLowerInvariant() switch
        {
            "jq" => OutputTarget.Jq,
            "python" or "py" => OutputTarget.Python,
            "powershell" or "ps" or "pwsh" => OutputTarget.PowerShell,
            "jsonpath" or "jpath" => OutputTarget.JsonPath,
            "jmespath" or "jmes" => OutputTarget.JmesPath,
            "js" or "javascript" or "ts" or "typescript" or "node" => OutputTarget.JavaScript,
            "cs" or "csharp" or "c#" or "dotnet" => OutputTarget.CSharp,
            "sql" => OutputTarget.Sql,
            "go" or "golang" or "gjson" => OutputTarget.Go,
            "yq" => OutputTarget.Yq,
            _ => throw new ArgumentException($"Unknown target '{value}'. Valid targets: jq, python, powershell, jsonpath, jmespath, js, csharp, sql, go, yq.")
        };

        private static string ParseOutputMode(string value) => value.Trim().ToLowerInvariant() switch
        {
            "code" or "command" or "cmd" or "script" or "query" => "code",
            "expr" or "expression" or "filter" or "path" => "expr",
            "preview" or "value" or "values" => "preview",
            "all" => "all",
            _ => throw new ArgumentException($"Unknown mode '{value}'. Valid modes: code, expr, preview, all.")
        };

        private static JqMultiSelectMode ParseMultiMode(string value) => value.Trim().ToLowerInvariant() switch
        {
            "lines" or "comma" or "tuple" => JqMultiSelectMode.Comma,
            "array" or "list" => JqMultiSelectMode.Array,
            "object" or "dict" or "hash" => JqMultiSelectMode.Object,
            _ => throw new ArgumentException($"Unknown multi-field mode '{value}'. Valid modes: lines, array, object.")
        };

        private static JqCommandShell ParseShell(string value) => value.Trim().ToLowerInvariant() switch
        {
            "bash" or "zsh" or "sh" => JqCommandShell.BashFile,
            "powershell" or "ps" or "pwsh" => JqCommandShell.PowerShellFile,
            "cmd" or "windows" => JqCommandShell.WindowsCmdFile,
            "bash-inline" or "inline" => JqCommandShell.BashInline,
            "ps-inline" or "powershell-inline" => JqCommandShell.PowerShellInline,
            "filter" => JqCommandShell.FilterOnly,
            _ => throw new ArgumentException($"Unknown shell '{value}'. Valid shells: bash, powershell, cmd, bash-inline, ps-inline, filter.")
        };

        private static PythonOutputFormat ParsePythonFormat(string value) => value.Trim().ToLowerInvariant() switch
        {
            "file" or "script" => PythonOutputFormat.ScriptFromFile,
            "inline" => PythonOutputFormat.ScriptInlineJson,
            "oneliner" or "one-liner" or "cli" => PythonOutputFormat.OneLinerFile,
            "expr" or "expression" => PythonOutputFormat.ExpressionOnly,
            _ => throw new ArgumentException($"Unknown format '{value}'. Valid formats: file, inline, oneliner, expr.")
        };

        private static CodeOutputFormat ParseCodeFormat(string value) => value.Trim().ToLowerInvariant() switch
        {
            "file" or "script" => CodeOutputFormat.ScriptFromFile,
            "inline" => CodeOutputFormat.ScriptInlineJson,
            "oneliner" or "one-liner" or "cli" => CodeOutputFormat.OneLinerFile,
            "expr" or "expression" or "path" => CodeOutputFormat.ExpressionOnly,
            _ => throw new ArgumentException($"Unknown format '{value}'. Valid formats: file, inline, oneliner, expr.")
        };

        private static JsonPathTarget ParseJsonPathTarget(string value) => value.Trim().ToLowerInvariant() switch
        {
            "standard" or "path" => JsonPathTarget.Standard,
            "kubectl" or "k8s" => JsonPathTarget.Kubectl,
            "postgres" or "pg" or "postgresql" => JsonPathTarget.PostgresJsonbPathQuery,
            "mysql" or "sqlite" => JsonPathTarget.MySqlSqliteJsonExtract,
            _ => throw new ArgumentException($"Unknown JSONPath target '{value}'. Valid values: standard, kubectl, postgres, mysql.")
        };

        private static JmesPathTarget ParseJmesPathTarget(string value) => value.Trim().ToLowerInvariant() switch
        {
            "standard" or "path" => JmesPathTarget.Standard,
            "aws" or "awscli" => JmesPathTarget.AwsCli,
            "azure" or "az" => JmesPathTarget.AzureCli,
            _ => throw new ArgumentException($"Unknown JMESPath target '{value}'. Valid values: standard, aws, azure.")
        };

        private static SqlDialect ParseSqlDialect(string value) => value.Trim().ToLowerInvariant() switch
        {
            "postgres" or "pg" or "postgresql" => SqlDialect.PostgreSql,
            "sqlserver" or "tsql" or "mssql" => SqlDialect.SqlServer,
            "mysql" => SqlDialect.MySql,
            "sqlite" => SqlDialect.Sqlite,
            _ => throw new ArgumentException($"Unknown SQL dialect '{value}'. Valid dialects: postgres, sqlserver, mysql, sqlite.")
        };

        private static void PrintHelp()
        {
            Console.WriteLine("""
                JsonPick — JSON Query & Code Extractor (GUI & CLI)

                USAGE:
                  jsonpick [options]
                  JSONhelper.exe [options]

                INPUT (provide one, or pipe JSON via stdin):
                  -i, --input <file>          Read JSON from a file
                  -j, --json <string>         Provide raw JSON inline
                  (stdin)                     Pipe JSON directly via standard input

                SELECTION:
                  -l, --list-fields           List all extractable fields & paths and exit
                  -f, --field <name|path>     Field name or path to extract (repeatable)
                  -a, --all-items             Convert array indices [0] to [] and unwrap arrays

                OUTPUT TARGET & MODE:
                  -t, --target <target>       Target generator (default: jq)
                                              jq, python, powershell, jsonpath, jmespath,
                                              js, csharp, sql, go, yq
                  -m, --mode <mode>           Output mode (default: code)
                                              code | expr | preview | all
                  --multi <mode>              Multi-field mode: lines | array | object

                TARGET OPTIONS:
                  -r, --raw                   jq: raw string output (-r)
                  -c, --compact               jq: compact JSON output (-c)
                  --safe                      Python (.get()), JS/TS (?.), C# (?.) null-safe
                  --json-out                  yq: JSON output (-o=json)
                  --shell <shell>             jq/yq: bash, powershell, cmd, bash-inline, ps-inline, filter
                  --format <fmt>              Code targets: file, inline, oneliner, expr
                  --jsonpath-target <t>       JSONPath: standard, kubectl, postgres, mysql
                  --jmespath-target <t>       JMESPath: standard, aws, azure
                  --dialect <d>               SQL: postgres, sqlserver, mysql, sqlite
                  --file-name <name>          Filename placeholder in generated commands

                GUI & HELP:
                  --gui                       Open GUI (optionally pre-loaded with --input/--json)
                  -h, --help                  Show this help message

                EXAMPLES:
                  JSONhelper.exe -i data.json --list-fields
                  JSONhelper.exe -i data.json -f name -t jq -r
                  JSONhelper.exe -i data.json -f first-name -t python --safe
                  JSONhelper.exe -i data.json -f id -f first-name --multi object -t jmespath --jmespath-target aws
                  JSONhelper.exe -i data.json -f first-name -t sql --dialect sqlserver
                  Get-Content data.json -Raw | JSONhelper.exe -f name -t powershell --mode expr
                """);
        }
    }
}
