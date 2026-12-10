using System.Drawing.Drawing2D;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace JSONhelper
{
    public enum OutputTarget
    {
        Jq = 0,
        Python = 1,
        PowerShell = 2,
        JsonPath = 3,
        JmesPath = 4,
        JavaScript = 5,
        CSharp = 6,
        Sql = 7,
        Go = 8,
        Yq = 9
    }

    public partial class Form1 : Form
    {
        private sealed record FormatChoice(string Label, object Value)
        {
            public override string ToString() => Label;
        }

        private sealed record MultiModeItem(string Label, JqMultiSelectMode Mode)
        {
            public override string ToString() => Label;
        }

        private static readonly JsonSerializerOptions PrettyJsonOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private FluentPalette _palette = FluentPalette.Light;
        private HelpForm? _helpForm;
        private JsonDocument? _currentDocument;
        private readonly Dictionary<string, JsonFieldInfo> _allFieldsByExactPath = new(StringComparer.Ordinal);
        private readonly List<string> _checkedExactPaths = [];
        private string? _selectedExactPath;
        private int _totalExtractableFieldCount;
        private int _totalTreeNodeCount;
        private bool _suppressSelectionEvents;
        private bool _suppressParseEvent;
        private bool _suppressTargetOptionEvents;
        private FluentButton? _lastCopiedButton;
        private string? _lastCopiedOriginalText;

        // Per-target remembered state
        private bool _jqRaw;
        private bool _jqCompact;
        private JqCommandShell _jqShell = JqCommandShell.BashFile;

        private bool _pythonSafe;
        private PythonOutputFormat _pythonFormat = PythonOutputFormat.ScriptFromFile;

        private CodeOutputFormat _psFormat = CodeOutputFormat.ScriptFromFile;
        private JsonPathTarget _jsonPathTarget = JsonPathTarget.Standard;
        private JmesPathTarget _jmesPathTarget = JmesPathTarget.AwsCli;

        private bool _jsSafe;
        private CodeOutputFormat _jsFormat = CodeOutputFormat.ScriptFromFile;

        private bool _csSafe;
        private CodeOutputFormat _csFormat = CodeOutputFormat.ScriptFromFile;

        private SqlDialect _sqlDialect = SqlDialect.PostgreSql;
        private CodeOutputFormat _goFormat = CodeOutputFormat.ScriptFromFile;

        private bool _yqJsonOut;
        private JqCommandShell _yqShell = JqCommandShell.BashFile;

        public Form1()
        {
            InitializeComponent();
            InitializeSharedOptionControls();
            WireEvents();

            var initialMode = FluentNativeChrome.DetectSystemTheme();
            ApplyTheme(initialMode == FluentThemeMode.Dark ? FluentPalette.Dark : FluentPalette.Light);
            ConfigureTargetControls();
            UpdateOptionControlStates();
            SetStatus("Ready", "Paste or type raw JSON to begin.", FluentBadgeKind.Neutral);
        }

        public void LoadInitialInput(string? rawJson, string? fileName)
        {
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                txtFileName.Text = fileName.Trim();
            }

            if (!string.IsNullOrEmpty(rawJson))
            {
                SetJsonInputText(rawJson, parseImmediately: true);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyNativeWindowStyling();
        }

        private OutputTarget ActiveTarget => (OutputTarget)Math.Clamp(pivotOutput.SelectedIndex, 0, 9);

        private void ApplyTheme(FluentPalette palette)
        {
            _palette = palette;
            bool isDark = palette.Mode == FluentThemeMode.Dark;

            SuspendLayout();
            try
            {
                BackColor = palette.CanvasBackground;
                ForeColor = palette.TextPrimary;
                pnlAppHeader.BackColor = palette.CanvasBackground;
                flpBrand.BackColor = palette.CanvasBackground;
                flpHeaderActions.BackColor = palette.CanvasBackground;
                pnlStatusBar.BackColor = palette.CanvasBackground;

                splitMain.BackColor = palette.CanvasBackground;
                splitMain.Panel1.BackColor = palette.CanvasBackground;
                splitMain.Panel2.BackColor = palette.CanvasBackground;
                splitTop.BackColor = palette.CanvasBackground;
                splitTop.Panel1.BackColor = palette.CanvasBackground;
                splitTop.Panel2.BackColor = palette.CanvasBackground;
                splitBottom.BackColor = palette.CanvasBackground;
                splitBottom.Panel1.BackColor = palette.CanvasBackground;
                splitBottom.Panel2.BackColor = palette.CanvasBackground;

                lblAppTitle.ForeColor = palette.TextPrimary;
                lblAppSubtitle.ForeColor = palette.TextSecondary;
                btnHelp.ApplyPalette(palette);
                btnThemeToggle.Text = isDark ? "☀  Light" : "☾  Dark";
                btnThemeToggle.ApplyPalette(palette);

                cardJsonInput.ApplyPalette(palette);
                cardFields.ApplyPalette(palette);
                cardOutput.ApplyPalette(palette);
                cardPreview.ApplyPalette(palette);

                tlpLeft.BackColor = palette.CardBackground;
                tlpLeftHeader.BackColor = palette.CardBackground;
                flpLeftActions.BackColor = palette.CardBackground;
                tlpRight.BackColor = palette.CardBackground;
                tlpRightHeader.BackColor = palette.CardBackground;
                flpRightActions.BackColor = palette.CardBackground;
                pnlFieldViewHost.BackColor = palette.CardBackground;

                tlpOutputLeft.BackColor = palette.CardBackground;
                flpSharedOptions.BackColor = palette.CardBackground;
                flpTargetOptions.BackColor = palette.CardBackground;
                tlpOutputExprRow.BackColor = palette.CardBackground;
                tlpOutputCodeRow.BackColor = palette.CardBackground;
                tlpPreview.BackColor = palette.CardBackground;

                lblJsonInput.ForeColor = palette.TextPrimary;
                lblFieldsHeader.ForeColor = palette.TextPrimary;
                lblTreeHint.ForeColor = palette.TextSecondary;
                lblFileName.ForeColor = palette.TextSecondary;
                lblMultiMode.ForeColor = palette.TextSecondary;
                lblTargetFormat.ForeColor = palette.TextSecondary;
                lblOutputExpr.ForeColor = palette.TextPrimary;
                lblOutputCode.ForeColor = palette.TextPrimary;
                lblPreviewHeader.ForeColor = palette.TextPrimary;

                chkIterateArrays.ApplyPalette(palette);
                chkTargetOpt1.ApplyPalette(palette);
                chkTargetOpt2.ApplyPalette(palette);

                ApplyComboBoxPalette(cmbMultiMode, palette);
                ApplyComboBoxPalette(cmbTargetFormat, palette);

                btnPaste.ApplyPalette(palette);
                btnFormat.ApplyPalette(palette);
                btnClear.ApplyPalette(palette);
                btnExpandAll.ApplyPalette(palette);
                btnCollapseAll.ApplyPalette(palette);
                btnClearChecks.ApplyPalette(palette);
                btnCopyExpr.ApplyPalette(palette);
                btnCopyCode.ApplyPalette(palette);

                pivotFieldView.ApplyPalette(palette);
                pivotOutput.ApplyPalette(palette);

                hostJsonInput.ApplyPalette(palette, palette.SubtleSurface);
                hostFieldFilter.ApplyPalette(palette, palette.InputBackground);
                hostFieldsList.ApplyPalette(palette, palette.SubtleSurface);
                hostJsonTree.ApplyPalette(palette, palette.SubtleSurface);
                hostFileName.ApplyPalette(palette, palette.InputBackground);
                hostOutputExpr.ApplyPalette(palette, palette.SubtleSurface);
                ApplyCodeSurfaceTint();
                hostPreview.ApplyPalette(palette, palette.SubtleSurface);

                tvJsonFields.LineColor = palette.Divider;
                foreach (TreeNode root in tvJsonFields.Nodes)
                {
                    ApplyTreeNodePalette(root);
                }

                pillStatus.ApplyPalette(palette);
                lblStatusText.ForeColor = pillStatus.Kind == FluentBadgeKind.Danger
                    ? palette.DangerForeground
                    : palette.TextSecondary;

                lvFields.Invalidate();
                tvJsonFields.Invalidate();
            }
            finally
            {
                ResumeLayout(true);
            }

            ApplyNativeWindowStyling();

            if (_helpForm is { IsDisposed: false })
            {
                _helpForm.ApplyTheme(palette);
            }
        }

        private void ApplyCodeSurfaceTint()
        {
            Color surface = ActiveTarget switch
            {
                OutputTarget.Python or OutputTarget.JavaScript or OutputTarget.CSharp or OutputTarget.Go => _palette.PythonCodeBackground,
                _ => _palette.JqCodeBackground
            };
            hostOutputCode.ApplyPalette(_palette, surface);
        }

        private void ApplyNativeWindowStyling()
        {
            if (!IsHandleCreated)
            {
                return;
            }

            FluentNativeChrome.ApplyWindowChrome(this, _palette);
            FluentNativeChrome.ApplyNativeControlTheme(tvJsonFields, _palette.Mode);
            FluentNativeChrome.ApplyNativeControlTheme(lvFields, _palette.Mode);
            FluentNativeChrome.ApplyNativeControlTheme(txtJsonInput, _palette.Mode);
            FluentNativeChrome.ApplyNativeControlTheme(txtOutputCode, _palette.Mode);
            FluentNativeChrome.ApplyNativeControlTheme(txtPreview, _palette.Mode);
            FluentNativeChrome.ApplyNativeControlTheme(cmbMultiMode, _palette.Mode);
            FluentNativeChrome.ApplyNativeControlTheme(cmbTargetFormat, _palette.Mode);
        }

        private static void ApplyComboBoxPalette(ComboBox cmb, FluentPalette palette)
        {
            cmb.BackColor = palette.ControlRest;
            cmb.ForeColor = palette.TextPrimary;
        }

        private void ApplyTreeNodePalette(TreeNode node)
        {
            if (node.Tag is JsonFieldInfo info)
            {
                bool isWildcard = info.Segments.Any(s => s.IsArrayWildcard);
                node.ForeColor = isWildcard ? _palette.AccentText : _palette.TextPrimary;
            }
            else
            {
                node.ForeColor = _palette.TextTertiary;
            }

            foreach (TreeNode child in node.Nodes)
            {
                ApplyTreeNodePalette(child);
            }
        }

        private void InitializeSharedOptionControls()
        {
            cmbMultiMode.Items.AddRange(
            [
                new MultiModeItem("Lines / Tuple", JqMultiSelectMode.Comma),
                new MultiModeItem("Array / List ([a, b])", JqMultiSelectMode.Array),
                new MultiModeItem("Object / Dict ({k: v})", JqMultiSelectMode.Object)
            ]);
            cmbMultiMode.SelectedIndex = 0;
        }

        private void ConfigureTargetControls()
        {
            _suppressTargetOptionEvents = true;
            try
            {
                RestoreCopyButtonText();
                cmbTargetFormat.Items.Clear();

                switch (ActiveTarget)
                {
                    case OutputTarget.Jq:
                        ConfigureCheckbox(chkTargetOpt1, visible: true, "Raw (-r)", _jqRaw, "Output raw strings without JSON quotes (-r)");
                        ConfigureCheckbox(chkTargetOpt2, visible: true, "Compact (-c)", _jqCompact, "Compact JSON output onto a single line (-c)");
                        lblTargetFormat.Text = "Shell:";
                        PopulateFormatChoices(GetShellChoices(), _jqShell);
                        lblOutputExpr.Text = "jq Filter";
                        btnCopyExpr.Text = "Copy Filter";
                        lblOutputCode.Text = "jq Command";
                        btnCopyCode.Text = "Copy Command";
                        txtOutputCode.WordWrap = true;
                        txtOutputCode.ScrollBars = ScrollBars.Vertical;
                        break;

                    case OutputTarget.Python:
                        ConfigureCheckbox(chkTargetOpt1, visible: true, "Safe (.get())", _pythonSafe, "Use .get() and bounds checks so missing keys return None or []");
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Format:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("Script (from file)", PythonOutputFormat.ScriptFromFile),
                            new FormatChoice("Script (inline JSON)", PythonOutputFormat.ScriptInlineJson),
                            new FormatChoice("One-liner (python -c, file)", PythonOutputFormat.OneLinerFile),
                            new FormatChoice("Expression only", PythonOutputFormat.ExpressionOnly)
                        ], _pythonFormat);
                        lblOutputExpr.Text = "Expression";
                        btnCopyExpr.Text = "Copy Expr";
                        lblOutputCode.Text = "Python Code";
                        btnCopyCode.Text = "Copy Code";
                        txtOutputCode.WordWrap = false;
                        txtOutputCode.ScrollBars = ScrollBars.Both;
                        break;

                    case OutputTarget.PowerShell:
                        ConfigureCheckbox(chkTargetOpt1, visible: false, string.Empty, false, null);
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Format:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("Script (from file)", CodeOutputFormat.ScriptFromFile),
                            new FormatChoice("Script (inline JSON)", CodeOutputFormat.ScriptInlineJson),
                            new FormatChoice("One-liner (from file)", CodeOutputFormat.OneLinerFile),
                            new FormatChoice("Expression only", CodeOutputFormat.ExpressionOnly)
                        ], _psFormat);
                        lblOutputExpr.Text = "Expression";
                        btnCopyExpr.Text = "Copy Expr";
                        lblOutputCode.Text = "PowerShell";
                        btnCopyCode.Text = "Copy Code";
                        txtOutputCode.WordWrap = false;
                        txtOutputCode.ScrollBars = ScrollBars.Both;
                        break;

                    case OutputTarget.JsonPath:
                        ConfigureCheckbox(chkTargetOpt1, visible: false, string.Empty, false, null);
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Target:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("Standard JSONPath", JsonPathTarget.Standard),
                            new FormatChoice("kubectl (-o jsonpath)", JsonPathTarget.Kubectl),
                            new FormatChoice("PostgreSQL (jsonb_path_query)", JsonPathTarget.PostgresJsonbPathQuery),
                            new FormatChoice("MySQL / SQLite (JSON_EXTRACT)", JsonPathTarget.MySqlSqliteJsonExtract)
                        ], _jsonPathTarget);
                        lblOutputExpr.Text = "JSONPath";
                        btnCopyExpr.Text = "Copy Path";
                        lblOutputCode.Text = "Usage";
                        btnCopyCode.Text = "Copy Usage";
                        txtOutputCode.WordWrap = true;
                        txtOutputCode.ScrollBars = ScrollBars.Vertical;
                        break;

                    case OutputTarget.JmesPath:
                        ConfigureCheckbox(chkTargetOpt1, visible: false, string.Empty, false, null);
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "CLI Target:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("AWS CLI (--query)", JmesPathTarget.AwsCli),
                            new FormatChoice("Azure CLI (--query)", JmesPathTarget.AzureCli),
                            new FormatChoice("JMESPath only", JmesPathTarget.Standard)
                        ], _jmesPathTarget);
                        lblOutputExpr.Text = "JMESPath";
                        btnCopyExpr.Text = "Copy Path";
                        lblOutputCode.Text = "CLI Command";
                        btnCopyCode.Text = "Copy Command";
                        txtOutputCode.WordWrap = true;
                        txtOutputCode.ScrollBars = ScrollBars.Vertical;
                        break;

                    case OutputTarget.JavaScript:
                        ConfigureCheckbox(chkTargetOpt1, visible: true, "Optional (?.)", _jsSafe, "Use optional chaining (?.) and nullish fallbacks (?? [])");
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Format:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("Node.js Script (from file)", CodeOutputFormat.ScriptFromFile),
                            new FormatChoice("Script (inline JSON)", CodeOutputFormat.ScriptInlineJson),
                            new FormatChoice("One-liner (node -e, file)", CodeOutputFormat.OneLinerFile),
                            new FormatChoice("Expression only", CodeOutputFormat.ExpressionOnly)
                        ], _jsFormat);
                        lblOutputExpr.Text = "Expression";
                        btnCopyExpr.Text = "Copy Expr";
                        lblOutputCode.Text = "JS / TS Code";
                        btnCopyCode.Text = "Copy Code";
                        txtOutputCode.WordWrap = false;
                        txtOutputCode.ScrollBars = ScrollBars.Both;
                        break;

                    case OutputTarget.CSharp:
                        ConfigureCheckbox(chkTargetOpt1, visible: true, "Null-safe (?.)", _csSafe, "Use null-conditional indexing (?[]) and safe JsonArray casts");
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Format:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("C# Script (from file)", CodeOutputFormat.ScriptFromFile),
                            new FormatChoice("C# Script (inline JSON)", CodeOutputFormat.ScriptInlineJson),
                            new FormatChoice("Expression only", CodeOutputFormat.ExpressionOnly)
                        ], _csFormat);
                        lblOutputExpr.Text = "Expression";
                        btnCopyExpr.Text = "Copy Expr";
                        lblOutputCode.Text = "C# Code";
                        btnCopyCode.Text = "Copy Code";
                        txtOutputCode.WordWrap = false;
                        txtOutputCode.ScrollBars = ScrollBars.Both;
                        break;

                    case OutputTarget.Sql:
                        ConfigureCheckbox(chkTargetOpt1, visible: false, string.Empty, false, null);
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Dialect:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("PostgreSQL (jsonb)", SqlDialect.PostgreSql),
                            new FormatChoice("SQL Server (T-SQL)", SqlDialect.SqlServer),
                            new FormatChoice("MySQL", SqlDialect.MySql),
                            new FormatChoice("SQLite", SqlDialect.Sqlite)
                        ], _sqlDialect);
                        lblOutputExpr.Text = "Expression";
                        btnCopyExpr.Text = "Copy Expr";
                        lblOutputCode.Text = "SQL Query";
                        btnCopyCode.Text = "Copy SQL";
                        txtOutputCode.WordWrap = false;
                        txtOutputCode.ScrollBars = ScrollBars.Both;
                        break;

                    case OutputTarget.Go:
                        ConfigureCheckbox(chkTargetOpt1, visible: false, string.Empty, false, null);
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Format:";
                        PopulateFormatChoices(
                        [
                            new FormatChoice("Go Script (from file, gjson)", CodeOutputFormat.ScriptFromFile),
                            new FormatChoice("Go Script (inline JSON, gjson)", CodeOutputFormat.ScriptInlineJson),
                            new FormatChoice("gjson Path only", CodeOutputFormat.ExpressionOnly)
                        ], _goFormat);
                        lblOutputExpr.Text = "gjson Path";
                        btnCopyExpr.Text = "Copy Path";
                        lblOutputCode.Text = "Go Code";
                        btnCopyCode.Text = "Copy Code";
                        txtOutputCode.WordWrap = false;
                        txtOutputCode.ScrollBars = ScrollBars.Both;
                        break;

                    case OutputTarget.Yq:
                        ConfigureCheckbox(chkTargetOpt1, visible: true, "JSON (-o=json)", _yqJsonOut, "Format yq output as JSON (-o=json)");
                        ConfigureCheckbox(chkTargetOpt2, visible: false, string.Empty, false, null);
                        lblTargetFormat.Text = "Shell:";
                        PopulateFormatChoices(GetShellChoices(), _yqShell);
                        lblOutputExpr.Text = "yq Filter";
                        btnCopyExpr.Text = "Copy Filter";
                        lblOutputCode.Text = "yq Command";
                        btnCopyCode.Text = "Copy Command";
                        txtOutputCode.WordWrap = true;
                        txtOutputCode.ScrollBars = ScrollBars.Vertical;
                        break;
                }

                ApplyCodeSurfaceTint();
            }
            finally
            {
                _suppressTargetOptionEvents = false;
            }
        }

        private static FormatChoice[] GetShellChoices() =>
        [
            new FormatChoice("Bash / zsh (file)", JqCommandShell.BashFile),
            new FormatChoice("PowerShell (file)", JqCommandShell.PowerShellFile),
            new FormatChoice("Windows CMD (file)", JqCommandShell.WindowsCmdFile),
            new FormatChoice("Bash / zsh (inline JSON)", JqCommandShell.BashInline),
            new FormatChoice("PowerShell (inline JSON)", JqCommandShell.PowerShellInline),
            new FormatChoice("Filter only", JqCommandShell.FilterOnly)
        ];

        private void ConfigureCheckbox(FluentCheckBox chk, bool visible, string text, bool isChecked, string? tip)
        {
            chk.Visible = visible;
            chk.Text = text;
            chk.Checked = isChecked;
            chk.ApplyPalette(_palette);
            toolTip.SetToolTip(chk, tip);
        }

        private void PopulateFormatChoices(FormatChoice[] choices, object selectedValue)
        {
            cmbTargetFormat.Items.AddRange(choices);
            int idx = Array.FindIndex(choices, c => Equals(c.Value, selectedValue));
            cmbTargetFormat.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void SaveActiveTargetOptions()
        {
            if (_suppressTargetOptionEvents)
            {
                return;
            }

            object? selectedFormat = (cmbTargetFormat.SelectedItem as FormatChoice)?.Value;

            switch (ActiveTarget)
            {
                case OutputTarget.Jq:
                    _jqRaw = chkTargetOpt1.Checked;
                    _jqCompact = chkTargetOpt2.Checked;
                    if (selectedFormat is JqCommandShell shell) _jqShell = shell;
                    break;

                case OutputTarget.Python:
                    _pythonSafe = chkTargetOpt1.Checked;
                    if (selectedFormat is PythonOutputFormat pf) _pythonFormat = pf;
                    break;

                case OutputTarget.PowerShell:
                    if (selectedFormat is CodeOutputFormat psf) _psFormat = psf;
                    break;

                case OutputTarget.JsonPath:
                    if (selectedFormat is JsonPathTarget jpt) _jsonPathTarget = jpt;
                    break;

                case OutputTarget.JmesPath:
                    if (selectedFormat is JmesPathTarget jmt) _jmesPathTarget = jmt;
                    break;

                case OutputTarget.JavaScript:
                    _jsSafe = chkTargetOpt1.Checked;
                    if (selectedFormat is CodeOutputFormat jsf) _jsFormat = jsf;
                    break;

                case OutputTarget.CSharp:
                    _csSafe = chkTargetOpt1.Checked;
                    if (selectedFormat is CodeOutputFormat csf) _csFormat = csf;
                    break;

                case OutputTarget.Sql:
                    if (selectedFormat is SqlDialect sd) _sqlDialect = sd;
                    break;

                case OutputTarget.Go:
                    if (selectedFormat is CodeOutputFormat gf) _goFormat = gf;
                    break;

                case OutputTarget.Yq:
                    _yqJsonOut = chkTargetOpt1.Checked;
                    if (selectedFormat is JqCommandShell yqs) _yqShell = yqs;
                    break;
            }
        }

        private void WireEvents()
        {
            KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.F1)
                {
                    ShowHelpDialog();
                    e.Handled = true;
                }
            };

            btnHelp.Click += (_, _) => ShowHelpDialog();

            btnThemeToggle.Click += (_, _) =>
            {
                var next = _palette.Mode == FluentThemeMode.Light
                    ? FluentPalette.Dark
                    : FluentPalette.Light;
                ApplyTheme(next);
            };

            btnPaste.Click += (_, _) => PasteFromClipboard();
            btnFormat.Click += (_, _) => FormatJsonInput();
            btnClear.Click += (_, _) => ClearAll();
            txtJsonInput.TextChanged += (_, _) =>
            {
                if (_suppressParseEvent)
                {
                    return;
                }
                btnClear.Enabled = !string.IsNullOrEmpty(txtJsonInput.Text);
                parseDebounceTimer.Stop();
                parseDebounceTimer.Start();
            };
            txtJsonInput.KeyDown += TxtJsonInput_KeyDown;

            btnExpandAll.Click += (_, _) =>
            {
                tvJsonFields.BeginUpdate();
                tvJsonFields.ExpandAll();
                tvJsonFields.EndUpdate();
            };
            btnCollapseAll.Click += (_, _) =>
            {
                tvJsonFields.BeginUpdate();
                tvJsonFields.CollapseAll();
                if (tvJsonFields.Nodes.Count > 0)
                {
                    tvJsonFields.Nodes[0].Expand();
                }
                tvJsonFields.EndUpdate();
            };
            btnClearChecks.Click += (_, _) => ClearAllChecks();

            txtFieldFilter.TextChanged += (_, _) =>
            {
                filterDebounceTimer.Stop();
                filterDebounceTimer.Start();
            };

            pivotFieldView.SelectedIndexChanged += (_, _) =>
            {
                bool showTree = pivotFieldView.SelectedIndex == 1;
                hostFieldsList.Visible = !showTree;
                hostJsonTree.Visible = showTree;
                UpdateOptionControlStates();
            };

            lvFields.SelectedIndexChanged += LvFields_SelectedIndexChanged;
            lvFields.ItemChecked += LvFields_ItemChecked;
            lvFields.Resize += (_, _) => ResizeFieldListColumns();
            lvFields.DrawColumnHeader += LvFields_DrawColumnHeader;
            lvFields.DrawItem += LvFields_DrawItem;
            lvFields.DrawSubItem += LvFields_DrawSubItem;

            tvJsonFields.AfterSelect += TvJsonFields_AfterSelect;
            tvJsonFields.AfterCheck += TvJsonFields_AfterCheck;

            pivotOutput.SelectedIndexChanged += (_, _) =>
            {
                ConfigureTargetControls();
                UpdateOptionControlStates();
                UpdateOutputs();
            };

            chkIterateArrays.CheckedChanged += (_, _) => UpdateOutputs();
            txtFileName.TextChanged += (_, _) => UpdateOutputs();
            cmbMultiMode.SelectedIndexChanged += (_, _) => UpdateOutputs();

            chkTargetOpt1.CheckedChanged += (_, _) =>
            {
                SaveActiveTargetOptions();
                UpdateOutputs();
            };
            chkTargetOpt2.CheckedChanged += (_, _) =>
            {
                SaveActiveTargetOptions();
                UpdateOutputs();
            };
            cmbTargetFormat.SelectedIndexChanged += (_, _) =>
            {
                SaveActiveTargetOptions();
                UpdateOptionControlStates();
                UpdateOutputs();
            };

            btnCopyExpr.Click += (_, _) => CopyToClipboard(txtOutputExpr.Text, btnCopyExpr);
            btnCopyCode.Click += (_, _) => CopyToClipboard(txtOutputCode.Text, btnCopyCode);

            parseDebounceTimer.Tick += (_, _) =>
            {
                parseDebounceTimer.Stop();
                ParseAndRenderJson();
            };
            filterDebounceTimer.Tick += (_, _) =>
            {
                filterDebounceTimer.Stop();
                RebuildSelectorsFromCurrentDocument();
            };
            copyFeedbackTimer.Tick += (_, _) =>
            {
                copyFeedbackTimer.Stop();
                RestoreCopyButtonText();
            };
        }

        private void LvFields_DrawColumnHeader(object? sender, DrawListViewColumnHeaderEventArgs e)
        {
            var g = e.Graphics;
            using (var bg = new SolidBrush(_palette.CardBackground))
            {
                g.FillRectangle(bg, e.Bounds);
            }

            using (var dividerPen = new Pen(_palette.Divider, 1f))
            {
                g.DrawLine(dividerPen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                if (e.ColumnIndex > 0)
                {
                    g.DrawLine(dividerPen, e.Bounds.Left, e.Bounds.Top + 5, e.Bounds.Left, e.Bounds.Bottom - 5);
                }
            }

            var textRect = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 12), e.Bounds.Height);
            TextRenderer.DrawText(
                g,
                e.Header?.Text ?? string.Empty,
                FluentTypography.CaptionStrong,
                textRect,
                _palette.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private void LvFields_DrawItem(object? sender, DrawListViewItemEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color rowBg = e.Item.Selected
                ? _palette.AccentSubtleFill
                : _palette.SubtleSurface;

            using (var bgBrush = new SolidBrush(rowBg))
            {
                g.FillRectangle(bgBrush, e.Bounds);
            }

            if (e.Item.Selected)
            {
                var pill = new RectangleF(e.Bounds.Left + 2f, e.Bounds.Top + 4f, 3f, Math.Max(8f, e.Bounds.Height - 8f));
                using var pillPath = FluentDrawing.CreateRoundedRect(pill, 1.5f);
                using var accentBrush = new SolidBrush(_palette.AccentPrimary);
                g.FillPath(accentBrush, pillPath);
            }

            using var rowPen = new Pen(_palette.Divider, 1f);
            g.DrawLine(rowPen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        private void LvFields_DrawSubItem(object? sender, DrawListViewSubItemEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var field = e.Item?.Tag as JsonFieldInfo;
            bool isWildcard = field is not null && field.Segments.Any(s => s.IsArrayWildcard);

            Rectangle textBounds;
            if (e.ColumnIndex == 0 && e.Item is not null)
            {
                int boxSize = 15;
                int boxX = e.Bounds.X + 7;
                int boxY = e.Bounds.Y + (e.Bounds.Height - boxSize) / 2;
                var boxRect = new RectangleF(boxX, boxY, boxSize, boxSize);

                using var boxPath = FluentDrawing.CreateRoundedRect(boxRect, 3f);
                if (e.Item.Checked)
                {
                    using var fillBrush = new SolidBrush(_palette.AccentPrimary);
                    g.FillPath(fillBrush, boxPath);

                    using var checkPen = new Pen(_palette.AccentForeground, 1.8f)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    };
                    g.DrawLines(checkPen,
                    [
                        new PointF(boxX + 3.2f, boxY + 7.6f),
                        new PointF(boxX + 6.2f, boxY + 10.6f),
                        new PointF(boxX + 11.6f, boxY + 4.4f)
                    ]);
                }
                else
                {
                    using var fillBrush = new SolidBrush(_palette.InputBackground);
                    g.FillPath(fillBrush, boxPath);
                    using var borderPen = new Pen(_palette.ControlBottomStroke, 1f);
                    g.DrawPath(borderPen, boxPath);
                }

                textBounds = new Rectangle(e.Bounds.X + 28, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 32), e.Bounds.Height);
            }
            else
            {
                textBounds = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 12), e.Bounds.Height);
            }

            Color textColor = e.ColumnIndex switch
            {
                0 => isWildcard ? _palette.AccentText : _palette.TextPrimary,
                1 => isWildcard ? _palette.AccentText : _palette.TextSecondary,
                _ => _palette.TextSecondary
            };

            Font font = e.ColumnIndex == 0 && (e.Item?.Selected ?? false)
                ? FluentTypography.BodyStrong
                : FluentTypography.CodeSmall;

            TextRenderer.DrawText(
                g,
                e.SubItem?.Text ?? string.Empty,
                font,
                textBounds,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private void ResizeFieldListColumns()
        {
            if (lvFields.ClientSize.Width <= 0)
            {
                return;
            }

            int remaining = lvFields.ClientSize.Width - colFieldName.Width - colJqPath.Width - 6;
            if (remaining > 120)
            {
                colSampleValues.Width = remaining;
            }
        }

        private void ShowHelpDialog()
        {
            if (_helpForm is { IsDisposed: false })
            {
                _helpForm.ApplyTheme(_palette);
                if (_helpForm.WindowState == FormWindowState.Minimized)
                {
                    _helpForm.WindowState = FormWindowState.Normal;
                }
                _helpForm.BringToFront();
                _helpForm.Focus();
                return;
            }

            _helpForm = new HelpForm(_palette);
            _helpForm.FormClosed += (_, _) => _helpForm = null;
            _helpForm.Show(this);
        }

        private void TxtJsonInput_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.A)
            {
                txtJsonInput.SelectAll();
                e.SuppressKeyPress = true;
            }
        }

        private void PasteFromClipboard()
        {
            if (!Clipboard.ContainsText())
            {
                SetStatus("Clipboard", "Clipboard does not contain text.", FluentBadgeKind.Danger);
                return;
            }

            string text = Clipboard.GetText();
            SetJsonInputText(text, parseImmediately: true);
        }

        private void FormatJsonInput()
        {
            if (_currentDocument is null)
            {
                ParseAndRenderJson();
                if (_currentDocument is null)
                {
                    return;
                }
            }

            string formatted = JsonSerializer.Serialize(_currentDocument.RootElement, PrettyJsonOptions);
            SetJsonInputText(formatted, parseImmediately: true);
        }

        private void ClearAll()
        {
            parseDebounceTimer.Stop();
            filterDebounceTimer.Stop();

            _suppressParseEvent = true;
            txtJsonInput.Clear();
            _suppressParseEvent = false;

            txtFieldFilter.Clear();
            _currentDocument?.Dispose();
            _currentDocument = null;
            _allFieldsByExactPath.Clear();
            _checkedExactPaths.Clear();
            _selectedExactPath = null;
            _totalExtractableFieldCount = 0;
            _totalTreeNodeCount = 0;

            lvFields.Items.Clear();
            tvJsonFields.Nodes.Clear();
            ClearOutputTextBoxes();
            btnClearChecks.Enabled = false;
            UpdateOptionControlStates();
            SetStatus("Ready", "Paste or type raw JSON to begin.", FluentBadgeKind.Neutral);
        }

        private void SetJsonInputText(string text, bool parseImmediately)
        {
            parseDebounceTimer.Stop();
            _suppressParseEvent = true;
            txtJsonInput.Text = text.ReplaceLineEndings(Environment.NewLine);
            _suppressParseEvent = false;

            if (parseImmediately)
            {
                ParseAndRenderJson();
            }
        }

        private void ParseAndRenderJson()
        {
            string raw = txtJsonInput.Text;

            if (string.IsNullOrWhiteSpace(raw))
            {
                _currentDocument?.Dispose();
                _currentDocument = null;
                _allFieldsByExactPath.Clear();
                _checkedExactPaths.Clear();
                _selectedExactPath = null;
                _totalExtractableFieldCount = 0;
                _totalTreeNodeCount = 0;
                lvFields.Items.Clear();
                tvJsonFields.Nodes.Clear();
                ClearOutputTextBoxes();
                btnClearChecks.Enabled = false;
                UpdateOptionControlStates();
                SetStatus("Ready", "Paste or type raw JSON to begin.", FluentBadgeKind.Neutral);
                return;
            }

            try
            {
                var docOptions = new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                };

                var parsed = JsonDocument.Parse(raw, docOptions);
                _currentDocument?.Dispose();
                _currentDocument = parsed;

                IndexAllFields(parsed.RootElement);
                PruneStaleSelections();
                RebuildSelectorsFromCurrentDocument();
                UpdateOutputs();
            }
            catch (JsonException ex)
            {
                _currentDocument?.Dispose();
                _currentDocument = null;
                _allFieldsByExactPath.Clear();
                lvFields.Items.Clear();
                tvJsonFields.Nodes.Clear();
                ClearOutputTextBoxes();
                UpdateOptionControlStates();

                string location = ex.LineNumber.HasValue
                    ? $"Line {ex.LineNumber.Value + 1}, col {(ex.BytePositionInLine ?? 0) + 1}: "
                    : string.Empty;
                SetStatus("Invalid JSON", $"{location}{ex.Message}", FluentBadgeKind.Danger);
            }
        }

        private void IndexAllFields(JsonElement root)
        {
            _allFieldsByExactPath.Clear();

            var extractable = JsonTreeBuilder.BuildExtractableFields(root, filterText: null);
            _totalExtractableFieldCount = extractable.Count;
            foreach (var info in extractable)
            {
                _allFieldsByExactPath[info.ExactJqPath] = info;
            }

            var (fullRoot, nodeCount) = JsonTreeBuilder.BuildTree(root, filterText: null);
            _totalTreeNodeCount = nodeCount;

            void Collect(TreeNode node)
            {
                if (node.Tag is JsonFieldInfo info)
                {
                    _allFieldsByExactPath.TryAdd(info.ExactJqPath, info);
                }
                foreach (TreeNode child in node.Nodes)
                {
                    Collect(child);
                }
            }

            Collect(fullRoot);
        }

        private void PruneStaleSelections()
        {
            _checkedExactPaths.RemoveAll(path => !_allFieldsByExactPath.ContainsKey(path));
            if (_selectedExactPath is not null && !_allFieldsByExactPath.ContainsKey(_selectedExactPath))
            {
                _selectedExactPath = null;
            }
        }

        private void RebuildSelectorsFromCurrentDocument()
        {
            if (_currentDocument is null)
            {
                return;
            }

            string filter = txtFieldFilter.Text;
            var fields = JsonTreeBuilder.BuildExtractableFields(_currentDocument.RootElement, filter);
            var (rootNode, _) = JsonTreeBuilder.BuildTree(_currentDocument.RootElement, filter);

            _suppressSelectionEvents = true;
            lvFields.BeginUpdate();
            tvJsonFields.BeginUpdate();
            try
            {
                lvFields.Items.Clear();
                ListViewItem? itemToSelect = null;

                foreach (var field in fields)
                {
                    var item = new ListViewItem(field.DisplayName)
                    {
                        Tag = field,
                        Checked = _checkedExactPaths.Contains(field.ExactJqPath)
                    };
                    item.SubItems.Add(field.ExactJqPath);
                    item.SubItems.Add(field.ValueSummary);

                    lvFields.Items.Add(item);

                    if (_selectedExactPath is not null &&
                        string.Equals(field.ExactJqPath, _selectedExactPath, StringComparison.Ordinal))
                    {
                        itemToSelect = item;
                    }
                }

                if (itemToSelect is null && lvFields.Items.Count > 0)
                {
                    itemToSelect = lvFields.Items[0];
                    if (_selectedExactPath is null && itemToSelect.Tag is JsonFieldInfo defaultField)
                    {
                        _selectedExactPath = defaultField.ExactJqPath;
                    }
                }

                if (itemToSelect is not null)
                {
                    itemToSelect.Selected = true;
                    itemToSelect.EnsureVisible();
                }

                tvJsonFields.Nodes.Clear();
                tvJsonFields.Nodes.Add(rootNode);

                ApplyCheckedStatesToTree(rootNode);
                ApplyTreeNodePalette(rootNode);

                if (!string.IsNullOrWhiteSpace(filter) || _totalTreeNodeCount <= 50)
                {
                    rootNode.ExpandAll();
                }
                else
                {
                    ExpandToDepth(rootNode, maxDepth: 2);
                }

                TreeNode? nodeToSelect = _selectedExactPath is not null
                    ? FindNodeByExactPath(rootNode, _selectedExactPath)
                    : null;

                if (nodeToSelect is null && rootNode.Tag is JsonFieldInfo)
                {
                    nodeToSelect = rootNode.Nodes.Count > 0 ? rootNode.Nodes[0] : rootNode;
                    if (_selectedExactPath is null && nodeToSelect.Tag is JsonFieldInfo defaultInfo)
                    {
                        _selectedExactPath = defaultInfo.ExactJqPath;
                    }
                }

                if (nodeToSelect is not null)
                {
                    tvJsonFields.SelectedNode = nodeToSelect;
                    nodeToSelect.EnsureVisible();
                }
            }
            finally
            {
                tvJsonFields.EndUpdate();
                lvFields.EndUpdate();
                _suppressSelectionEvents = false;
            }

            ResizeFieldListColumns();
            UpdateOptionControlStates();
            UpdateOutputs();
        }

        private void ApplyCheckedStatesToTree(TreeNode node)
        {
            if (node.Tag is JsonFieldInfo info)
            {
                node.Checked = _checkedExactPaths.Contains(info.ExactJqPath);
            }

            foreach (TreeNode child in node.Nodes)
            {
                ApplyCheckedStatesToTree(child);
            }
        }

        private void SyncCheckStateAcrossViews(string exactPath, bool isChecked)
        {
            _suppressSelectionEvents = true;
            try
            {
                foreach (ListViewItem item in lvFields.Items)
                {
                    if (item.Tag is JsonFieldInfo info &&
                        string.Equals(info.ExactJqPath, exactPath, StringComparison.Ordinal))
                    {
                        if (item.Checked != isChecked)
                        {
                            item.Checked = isChecked;
                        }
                        break;
                    }
                }

                if (tvJsonFields.Nodes.Count > 0)
                {
                    var node = FindNodeByExactPath(tvJsonFields.Nodes[0], exactPath);
                    if (node is not null && node.Checked != isChecked)
                    {
                        node.Checked = isChecked;
                    }
                }
            }
            finally
            {
                _suppressSelectionEvents = false;
            }
        }

        private static void ExpandToDepth(TreeNode node, int maxDepth, int currentDepth = 0)
        {
            if (currentDepth >= maxDepth)
            {
                return;
            }

            node.Expand();
            foreach (TreeNode child in node.Nodes)
            {
                ExpandToDepth(child, maxDepth, currentDepth + 1);
            }
        }

        private static TreeNode? FindNodeByExactPath(TreeNode node, string exactPath)
        {
            if (node.Tag is JsonFieldInfo info &&
                string.Equals(info.ExactJqPath, exactPath, StringComparison.Ordinal))
            {
                return node;
            }

            foreach (TreeNode child in node.Nodes)
            {
                var found = FindNodeByExactPath(child, exactPath);
                if (found is not null)
                {
                    return found;
                }
            }

            return null;
        }

        private void LvFields_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_suppressSelectionEvents || lvFields.SelectedItems.Count == 0)
            {
                return;
            }

            if (lvFields.SelectedItems[0].Tag is JsonFieldInfo info)
            {
                _selectedExactPath = info.ExactJqPath;

                if (tvJsonFields.Nodes.Count > 0)
                {
                    var matchingNode = FindNodeByExactPath(tvJsonFields.Nodes[0], info.ExactJqPath);
                    if (matchingNode is not null)
                    {
                        _suppressSelectionEvents = true;
                        tvJsonFields.SelectedNode = matchingNode;
                        _suppressSelectionEvents = false;
                    }
                }

                UpdateOutputs();
            }
        }

        private void LvFields_ItemChecked(object? sender, ItemCheckedEventArgs e)
        {
            if (_suppressSelectionEvents)
            {
                return;
            }

            if (e.Item.Tag is not JsonFieldInfo info)
            {
                return;
            }

            if (e.Item.Checked)
            {
                if (!_checkedExactPaths.Contains(info.ExactJqPath))
                {
                    _checkedExactPaths.Add(info.ExactJqPath);
                }
            }
            else
            {
                _checkedExactPaths.Remove(info.ExactJqPath);
            }

            SyncCheckStateAcrossViews(info.ExactJqPath, e.Item.Checked);
            UpdateOptionControlStates();
            UpdateOutputs();
        }

        private void TvJsonFields_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            if (_suppressSelectionEvents)
            {
                return;
            }

            if (e.Node?.Tag is JsonFieldInfo info)
            {
                _selectedExactPath = info.ExactJqPath;

                _suppressSelectionEvents = true;
                lvFields.SelectedItems.Clear();
                foreach (ListViewItem item in lvFields.Items)
                {
                    if (item.Tag is JsonFieldInfo itemInfo &&
                        string.Equals(itemInfo.ExactJqPath, info.ExactJqPath, StringComparison.Ordinal))
                    {
                        item.Selected = true;
                        break;
                    }
                }
                _suppressSelectionEvents = false;

                UpdateOutputs();
            }
        }

        private void TvJsonFields_AfterCheck(object? sender, TreeViewEventArgs e)
        {
            if (_suppressSelectionEvents)
            {
                return;
            }

            if (e.Node?.Tag is not JsonFieldInfo info)
            {
                _suppressSelectionEvents = true;
                if (e.Node is not null)
                {
                    e.Node.Checked = false;
                }
                _suppressSelectionEvents = false;
                return;
            }

            if (e.Node.Checked)
            {
                if (!_checkedExactPaths.Contains(info.ExactJqPath))
                {
                    _checkedExactPaths.Add(info.ExactJqPath);
                }
            }
            else
            {
                _checkedExactPaths.Remove(info.ExactJqPath);
            }

            SyncCheckStateAcrossViews(info.ExactJqPath, e.Node.Checked);
            UpdateOptionControlStates();
            UpdateOutputs();
        }

        private void ClearAllChecks()
        {
            _checkedExactPaths.Clear();

            _suppressSelectionEvents = true;
            lvFields.BeginUpdate();
            tvJsonFields.BeginUpdate();
            try
            {
                foreach (ListViewItem item in lvFields.Items)
                {
                    item.Checked = false;
                }

                void UncheckRecursive(TreeNode node)
                {
                    node.Checked = false;
                    foreach (TreeNode child in node.Nodes)
                    {
                        UncheckRecursive(child);
                    }
                }

                foreach (TreeNode root in tvJsonFields.Nodes)
                {
                    UncheckRecursive(root);
                }
            }
            finally
            {
                tvJsonFields.EndUpdate();
                lvFields.EndUpdate();
                _suppressSelectionEvents = false;
            }

            UpdateOptionControlStates();
            UpdateOutputs();
        }

        private void ClearOutputTextBoxes()
        {
            txtOutputExpr.Clear();
            txtOutputCode.Clear();
            txtPreview.Clear();
        }

        private void UpdateOptionControlStates()
        {
            btnFormat.Enabled = _currentDocument is not null;
            btnClear.Enabled = !string.IsNullOrEmpty(txtJsonInput.Text);

            bool usesFile = ActiveTarget switch
            {
                OutputTarget.Jq => _jqShell is JqCommandShell.BashFile or JqCommandShell.PowerShellFile or JqCommandShell.WindowsCmdFile,
                OutputTarget.Python => _pythonFormat is PythonOutputFormat.ScriptFromFile or PythonOutputFormat.OneLinerFile,
                OutputTarget.PowerShell => _psFormat is CodeOutputFormat.ScriptFromFile or CodeOutputFormat.OneLinerFile,
                OutputTarget.JavaScript => _jsFormat is CodeOutputFormat.ScriptFromFile or CodeOutputFormat.OneLinerFile,
                OutputTarget.CSharp => _csFormat is CodeOutputFormat.ScriptFromFile,
                OutputTarget.Go => _goFormat is CodeOutputFormat.ScriptFromFile,
                OutputTarget.Yq => _yqShell is JqCommandShell.BashFile or JqCommandShell.PowerShellFile or JqCommandShell.WindowsCmdFile,
                _ => false
            };

            txtFileName.Enabled = usesFile;
            hostFileName.Enabled = usesFile;
            lblFileName.Enabled = usesFile;

            bool isTreeTab = pivotFieldView.SelectedIndex == 1;
            btnExpandAll.Enabled = isTreeTab;
            btnCollapseAll.Enabled = isTreeTab;

            bool supportsMultiMode = ActiveTarget is not (OutputTarget.JsonPath or OutputTarget.Sql or OutputTarget.Go);
            bool isMulti = _checkedExactPaths.Count > 1 && supportsMultiMode;
            cmbMultiMode.Enabled = isMulti;
            lblMultiMode.Enabled = isMulti;

            btnClearChecks.Enabled = _checkedExactPaths.Count > 0;
            btnClearChecks.Text = _checkedExactPaths.Count > 0
                ? $"Uncheck ({_checkedExactPaths.Count})"
                : "Uncheck All";
        }

        private void UpdateOutputs()
        {
            if (_currentDocument is null)
            {
                ClearOutputTextBoxes();
                return;
            }

            var selectedFields = ResolveActiveFields();
            bool iterateArrays = chkIterateArrays.Checked;
            var multiMode = GetSelectedMultiMode();
            string fileName = txtFileName.Text;
            string rawJson = txtJsonInput.Text;

            string exprText;
            string codeText;

            switch (ActiveTarget)
            {
                case OutputTarget.Jq:
                {
                    var jqOpts = new JqGenerationOptions(_jqRaw, _jqCompact, iterateArrays, _jqShell, multiMode, fileName);
                    exprText = JqQueryBuilder.BuildFilter(selectedFields, iterateArrays, multiMode);
                    codeText = JqQueryBuilder.BuildCommand(exprText, rawJson, jqOpts);
                    break;
                }
                case OutputTarget.Python:
                {
                    var pyOpts = new PythonGenerationOptions(_pythonSafe, iterateArrays, _pythonFormat, multiMode, fileName);
                    exprText = PythonQueryBuilder.BuildExpression(selectedFields, _pythonSafe, iterateArrays, multiMode);
                    codeText = PythonQueryBuilder.BuildCode(selectedFields, rawJson, pyOpts);
                    break;
                }
                case OutputTarget.PowerShell:
                {
                    exprText = PowerShellQueryBuilder.BuildExpression(selectedFields, iterateArrays, multiMode);
                    codeText = PowerShellQueryBuilder.BuildCode(selectedFields, rawJson, iterateArrays, multiMode, _psFormat, fileName);
                    break;
                }
                case OutputTarget.JsonPath:
                {
                    exprText = JsonPathQueryBuilder.BuildPath(selectedFields, iterateArrays);
                    codeText = JsonPathQueryBuilder.BuildUsage(selectedFields, iterateArrays, _jsonPathTarget);
                    break;
                }
                case OutputTarget.JmesPath:
                {
                    exprText = JmesPathQueryBuilder.BuildExpression(selectedFields, iterateArrays, multiMode);
                    codeText = JmesPathQueryBuilder.BuildCommand(selectedFields, iterateArrays, multiMode, _jmesPathTarget);
                    break;
                }
                case OutputTarget.JavaScript:
                {
                    exprText = JavaScriptQueryBuilder.BuildExpression(selectedFields, _jsSafe, iterateArrays, multiMode);
                    codeText = JavaScriptQueryBuilder.BuildCode(selectedFields, rawJson, _jsSafe, iterateArrays, multiMode, _jsFormat, fileName);
                    break;
                }
                case OutputTarget.CSharp:
                {
                    exprText = CSharpQueryBuilder.BuildExpression(selectedFields, _csSafe, iterateArrays, multiMode);
                    codeText = CSharpQueryBuilder.BuildCode(selectedFields, rawJson, _csSafe, iterateArrays, multiMode, _csFormat, fileName);
                    break;
                }
                case OutputTarget.Sql:
                {
                    exprText = SqlQueryBuilder.BuildExpression(selectedFields, iterateArrays, _sqlDialect);
                    codeText = SqlQueryBuilder.BuildQuery(selectedFields, iterateArrays, _sqlDialect);
                    break;
                }
                case OutputTarget.Go:
                {
                    exprText = GoGjsonQueryBuilder.BuildPath(selectedFields, iterateArrays);
                    codeText = GoGjsonQueryBuilder.BuildCode(selectedFields, rawJson, iterateArrays, _goFormat, fileName);
                    break;
                }
                case OutputTarget.Yq:
                {
                    exprText = JqQueryBuilder.BuildFilter(selectedFields, iterateArrays, multiMode);
                    codeText = YqQueryBuilder.BuildCommand(exprText, rawJson, _yqJsonOut, _yqShell, fileName);
                    break;
                }
                default:
                    exprText = string.Empty;
                    codeText = string.Empty;
                    break;
            }

            var previewOpts = new JqGenerationOptions(_jqRaw, _jqCompact, iterateArrays, _jqShell, multiMode, fileName);
            string preview = JqQueryBuilder.EvaluatePreview(_currentDocument.RootElement, selectedFields, previewOpts);

            txtOutputExpr.Text = exprText;
            txtOutputCode.Text = codeText.ReplaceLineEndings(Environment.NewLine);
            txtPreview.Text = preview;

            string selectionSummary = _checkedExactPaths.Count > 0
                ? $"Extracting {_checkedExactPaths.Count} checked {(_checkedExactPaths.Count == 1 ? "field" : "fields")}"
                : $"Selected: {exprText}";

            SetStatus(
                "Valid JSON",
                $"{_totalExtractableFieldCount} extractable fields  •  {selectionSummary}",
                FluentBadgeKind.Success);
        }

        private List<JsonFieldInfo> ResolveActiveFields()
        {
            var result = new List<JsonFieldInfo>();

            if (_checkedExactPaths.Count > 0)
            {
                foreach (string path in _checkedExactPaths)
                {
                    if (_allFieldsByExactPath.TryGetValue(path, out var info))
                    {
                        result.Add(info);
                    }
                }
                return result;
            }

            if (_selectedExactPath is not null &&
                _allFieldsByExactPath.TryGetValue(_selectedExactPath, out var selectedInfo))
            {
                result.Add(selectedInfo);
            }

            return result;
        }

        private JqMultiSelectMode GetSelectedMultiMode()
        {
            return cmbMultiMode.SelectedItem is MultiModeItem item
                ? item.Mode
                : JqMultiSelectMode.Comma;
        }

        private void CopyToClipboard(string text, FluentButton sourceButton)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            try
            {
                Clipboard.SetText(text);
                RestoreCopyButtonText();
                _lastCopiedButton = sourceButton;
                _lastCopiedOriginalText = sourceButton.Text;
                sourceButton.Text = "Copied ✓";
                copyFeedbackTimer.Stop();
                copyFeedbackTimer.Start();
            }
            catch (Exception ex)
            {
                SetStatus("Clipboard Error", ex.Message, FluentBadgeKind.Danger);
            }
        }

        private void RestoreCopyButtonText()
        {
            if (_lastCopiedButton is not null && _lastCopiedOriginalText is not null)
            {
                _lastCopiedButton.Text = _lastCopiedOriginalText;
            }
            _lastCopiedButton = null;
            _lastCopiedOriginalText = null;
        }

        private void SetStatus(string badgeText, string message, FluentBadgeKind kind)
        {
            pillStatus.SetState(badgeText, kind);
            lblStatusText.Text = message;
            lblStatusText.ForeColor = kind == FluentBadgeKind.Danger
                ? _palette.DangerForeground
                : _palette.TextSecondary;
        }
    }
}
