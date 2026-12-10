namespace JSONhelper
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        // App Header (Fluent 2 top bar)
        private Panel pnlAppHeader = null!;
        private FlowLayoutPanel flpBrand = null!;
        private Label lblAppTitle = null!;
        private Label lblAppSubtitle = null!;
        private FlowLayoutPanel flpHeaderActions = null!;
        private FluentButton btnHelp = null!;
        private FluentButton btnThemeToggle = null!;

        // Main layout splitters
        private SplitContainer splitMain = null!;
        private SplitContainer splitTop = null!;
        private SplitContainer splitBottom = null!;

        // Left top card (Raw JSON input)
        private FluentCardPanel cardJsonInput = null!;
        private TableLayoutPanel tlpLeft = null!;
        private TableLayoutPanel tlpLeftHeader = null!;
        private Label lblJsonInput = null!;
        private FlowLayoutPanel flpLeftActions = null!;
        private FluentButton btnPaste = null!;
        private FluentButton btnFormat = null!;
        private FluentButton btnClear = null!;
        private FluentInputHost hostJsonInput = null!;
        private TextBox txtJsonInput = null!;

        // Right top card (Field selector)
        private FluentCardPanel cardFields = null!;
        private TableLayoutPanel tlpRight = null!;
        private TableLayoutPanel tlpRightHeader = null!;
        private Label lblFieldsHeader = null!;
        private FlowLayoutPanel flpRightActions = null!;
        private FluentButton btnExpandAll = null!;
        private FluentButton btnCollapseAll = null!;
        private FluentButton btnClearChecks = null!;
        private FluentInputHost hostFieldFilter = null!;
        private TextBox txtFieldFilter = null!;
        private FluentPivotBar pivotFieldView = null!;
        private Label lblTreeHint = null!;
        private Panel pnlFieldViewHost = null!;
        private FluentInputHost hostFieldsList = null!;
        private ListView lvFields = null!;
        private ColumnHeader colFieldName = null!;
        private ColumnHeader colJqPath = null!;
        private ColumnHeader colSampleValues = null!;
        private FluentInputHost hostJsonTree = null!;
        private TreeView tvJsonFields = null!;

        // Bottom left card (Multi-target query & code generator)
        private FluentCardPanel cardOutput = null!;
        private TableLayoutPanel tlpOutputLeft = null!;
        private FluentPivotBar pivotOutput = null!;
        private FlowLayoutPanel flpSharedOptions = null!;
        private FluentCheckBox chkIterateArrays = null!;
        private Label lblFileName = null!;
        private FluentInputHost hostFileName = null!;
        private TextBox txtFileName = null!;
        private Label lblMultiMode = null!;
        private ComboBox cmbMultiMode = null!;

        // Dynamic target-specific options & unified output rows
        private FlowLayoutPanel flpTargetOptions = null!;
        private FluentCheckBox chkTargetOpt1 = null!;
        private FluentCheckBox chkTargetOpt2 = null!;
        private Label lblTargetFormat = null!;
        private ComboBox cmbTargetFormat = null!;

        private TableLayoutPanel tlpOutputExprRow = null!;
        private Label lblOutputExpr = null!;
        private FluentInputHost hostOutputExpr = null!;
        private TextBox txtOutputExpr = null!;
        private FluentButton btnCopyExpr = null!;

        private TableLayoutPanel tlpOutputCodeRow = null!;
        private Label lblOutputCode = null!;
        private FluentInputHost hostOutputCode = null!;
        private TextBox txtOutputCode = null!;
        private FluentButton btnCopyCode = null!;

        // Bottom right card (Extracted value preview)
        private FluentCardPanel cardPreview = null!;
        private TableLayoutPanel tlpPreview = null!;
        private Label lblPreviewHeader = null!;
        private FluentInputHost hostPreview = null!;
        private TextBox txtPreview = null!;

        // Fluent 2 bottom status bar
        private Panel pnlStatusBar = null!;
        private FluentStatusPill pillStatus = null!;
        private Label lblStatusText = null!;

        // Timers & tooltips
        private System.Windows.Forms.Timer parseDebounceTimer = null!;
        private System.Windows.Forms.Timer filterDebounceTimer = null!;
        private System.Windows.Forms.Timer copyFeedbackTimer = null!;
        private ToolTip toolTip = null!;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _currentDocument?.Dispose();
                components?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();

            pnlAppHeader = new Panel();
            flpBrand = new FlowLayoutPanel();
            lblAppTitle = new Label();
            lblAppSubtitle = new Label();
            flpHeaderActions = new FlowLayoutPanel();
            btnHelp = new FluentButton();
            btnThemeToggle = new FluentButton();

            splitMain = new SplitContainer();
            splitTop = new SplitContainer();
            splitBottom = new SplitContainer();

            cardJsonInput = new FluentCardPanel();
            tlpLeft = new TableLayoutPanel();
            tlpLeftHeader = new TableLayoutPanel();
            lblJsonInput = new Label();
            flpLeftActions = new FlowLayoutPanel();
            btnPaste = new FluentButton();
            btnFormat = new FluentButton();
            btnClear = new FluentButton();
            hostJsonInput = new FluentInputHost();
            txtJsonInput = new TextBox();

            cardFields = new FluentCardPanel();
            tlpRight = new TableLayoutPanel();
            tlpRightHeader = new TableLayoutPanel();
            lblFieldsHeader = new Label();
            flpRightActions = new FlowLayoutPanel();
            btnExpandAll = new FluentButton();
            btnCollapseAll = new FluentButton();
            btnClearChecks = new FluentButton();
            hostFieldFilter = new FluentInputHost();
            txtFieldFilter = new TextBox();
            pivotFieldView = new FluentPivotBar();
            lblTreeHint = new Label();
            pnlFieldViewHost = new Panel();
            hostFieldsList = new FluentInputHost();
            lvFields = new ListView();
            colFieldName = new ColumnHeader();
            colJqPath = new ColumnHeader();
            colSampleValues = new ColumnHeader();
            hostJsonTree = new FluentInputHost();
            tvJsonFields = new TreeView();

            cardOutput = new FluentCardPanel();
            tlpOutputLeft = new TableLayoutPanel();
            pivotOutput = new FluentPivotBar();
            flpSharedOptions = new FlowLayoutPanel();
            chkIterateArrays = new FluentCheckBox();
            lblFileName = new Label();
            hostFileName = new FluentInputHost();
            txtFileName = new TextBox();
            lblMultiMode = new Label();
            cmbMultiMode = new ComboBox();

            flpTargetOptions = new FlowLayoutPanel();
            chkTargetOpt1 = new FluentCheckBox();
            chkTargetOpt2 = new FluentCheckBox();
            lblTargetFormat = new Label();
            cmbTargetFormat = new ComboBox();

            tlpOutputExprRow = new TableLayoutPanel();
            lblOutputExpr = new Label();
            hostOutputExpr = new FluentInputHost();
            txtOutputExpr = new TextBox();
            btnCopyExpr = new FluentButton();

            tlpOutputCodeRow = new TableLayoutPanel();
            lblOutputCode = new Label();
            hostOutputCode = new FluentInputHost();
            txtOutputCode = new TextBox();
            btnCopyCode = new FluentButton();

            cardPreview = new FluentCardPanel();
            tlpPreview = new TableLayoutPanel();
            lblPreviewHeader = new Label();
            hostPreview = new FluentInputHost();
            txtPreview = new TextBox();

            pnlStatusBar = new Panel();
            pillStatus = new FluentStatusPill();
            lblStatusText = new Label();

            parseDebounceTimer = new System.Windows.Forms.Timer(components);
            filterDebounceTimer = new System.Windows.Forms.Timer(components);
            copyFeedbackTimer = new System.Windows.Forms.Timer(components);
            toolTip = new ToolTip(components);

            ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
            splitMain.Panel1.SuspendLayout();
            splitMain.Panel2.SuspendLayout();
            splitMain.SuspendLayout();

            ((System.ComponentModel.ISupportInitialize)splitTop).BeginInit();
            splitTop.Panel1.SuspendLayout();
            splitTop.Panel2.SuspendLayout();
            splitTop.SuspendLayout();

            ((System.ComponentModel.ISupportInitialize)splitBottom).BeginInit();
            splitBottom.Panel1.SuspendLayout();
            splitBottom.Panel2.SuspendLayout();
            splitBottom.SuspendLayout();

            pnlAppHeader.SuspendLayout();
            flpBrand.SuspendLayout();
            flpHeaderActions.SuspendLayout();
            cardJsonInput.SuspendLayout();
            tlpLeft.SuspendLayout();
            tlpLeftHeader.SuspendLayout();
            flpLeftActions.SuspendLayout();
            cardFields.SuspendLayout();
            tlpRight.SuspendLayout();
            tlpRightHeader.SuspendLayout();
            flpRightActions.SuspendLayout();
            pnlFieldViewHost.SuspendLayout();
            cardOutput.SuspendLayout();
            tlpOutputLeft.SuspendLayout();
            flpSharedOptions.SuspendLayout();
            flpTargetOptions.SuspendLayout();
            tlpOutputExprRow.SuspendLayout();
            tlpOutputCodeRow.SuspendLayout();
            cardPreview.SuspendLayout();
            tlpPreview.SuspendLayout();
            pnlStatusBar.SuspendLayout();
            SuspendLayout();

            //
            // pnlAppHeader
            //
            pnlAppHeader.Dock = DockStyle.Top;
            pnlAppHeader.Height = 40;
            pnlAppHeader.Padding = new Padding(2, 0, 2, 6);
            pnlAppHeader.Controls.Add(flpBrand);
            pnlAppHeader.Controls.Add(flpHeaderActions);

            flpBrand.AutoSize = true;
            flpBrand.Dock = DockStyle.Left;
            flpBrand.FlowDirection = FlowDirection.LeftToRight;
            flpBrand.WrapContents = false;
            flpBrand.Controls.Add(lblAppTitle);
            flpBrand.Controls.Add(lblAppSubtitle);

            lblAppTitle.AutoSize = true;
            lblAppTitle.Font = FluentTypography.Title;
            lblAppTitle.Margin = new Padding(0, 3, 10, 0);
            lblAppTitle.Text = "JsonPick";

            lblAppSubtitle.AutoSize = true;
            lblAppSubtitle.Font = FluentTypography.Body;
            lblAppSubtitle.Margin = new Padding(0, 8, 0, 0);
            lblAppSubtitle.Text = "JSON Query & Code Extractor";
            lblAppSubtitle.UseMnemonic = false;

            flpHeaderActions.AutoSize = true;
            flpHeaderActions.Dock = DockStyle.Right;
            flpHeaderActions.FlowDirection = FlowDirection.RightToLeft;
            flpHeaderActions.WrapContents = false;
            flpHeaderActions.Controls.Add(btnThemeToggle);
            flpHeaderActions.Controls.Add(btnHelp);

            btnHelp.Appearance = FluentButtonAppearance.Subtle;
            btnHelp.Margin = new Padding(4, 2, 0, 2);
            btnHelp.Text = "?  Help";
            btnHelp.Width = 84;
            toolTip.SetToolTip(btnHelp, "Open JsonPick Help & Use Cases (F1)");

            btnThemeToggle.Appearance = FluentButtonAppearance.Subtle;
            btnThemeToggle.Margin = new Padding(4, 2, 0, 2);
            btnThemeToggle.Text = "☾  Dark";
            btnThemeToggle.Width = 92;
            toolTip.SetToolTip(btnThemeToggle, "Switch between Fluent 2 Light and Dark mode");

            //
            // splitMain
            //
            splitMain.Dock = DockStyle.Fill;
            splitMain.Orientation = Orientation.Horizontal;
            splitMain.Size = new Size(1216, 706);
            splitMain.SplitterDistance = 370;
            splitMain.SplitterWidth = 10;
            splitMain.Panel1MinSize = 190;
            splitMain.Panel2MinSize = 250;
            splitMain.Panel1.Controls.Add(splitTop);
            splitMain.Panel2.Controls.Add(splitBottom);

            //
            // splitTop
            //
            splitTop.Dock = DockStyle.Fill;
            splitTop.Orientation = Orientation.Vertical;
            splitTop.Size = new Size(1216, 370);
            splitTop.SplitterDistance = 550;
            splitTop.SplitterWidth = 10;
            splitTop.Panel1MinSize = 280;
            splitTop.Panel2MinSize = 320;
            splitTop.Panel1.Controls.Add(cardJsonInput);
            splitTop.Panel2.Controls.Add(cardFields);

            //
            // splitBottom
            //
            splitBottom.Dock = DockStyle.Fill;
            splitBottom.Orientation = Orientation.Vertical;
            splitBottom.Size = new Size(1216, 326);
            splitBottom.SplitterDistance = 815;
            splitBottom.SplitterWidth = 10;
            splitBottom.Panel1MinSize = 480;
            splitBottom.Panel2MinSize = 240;
            splitBottom.Panel1.Controls.Add(cardOutput);
            splitBottom.Panel2.Controls.Add(cardPreview);

            //
            // cardJsonInput (Top-Left Card)
            //
            cardJsonInput.Dock = DockStyle.Fill;
            cardJsonInput.Padding = new Padding(12);
            cardJsonInput.Controls.Add(tlpLeft);

            tlpLeft.ColumnCount = 1;
            tlpLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpLeft.RowCount = 2;
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpLeft.Dock = DockStyle.Fill;
            tlpLeft.Controls.Add(tlpLeftHeader, 0, 0);
            tlpLeft.Controls.Add(hostJsonInput, 0, 1);

            tlpLeftHeader.AutoSize = true;
            tlpLeftHeader.ColumnCount = 2;
            tlpLeftHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpLeftHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpLeftHeader.RowCount = 1;
            tlpLeftHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpLeftHeader.Dock = DockStyle.Fill;
            tlpLeftHeader.Margin = new Padding(0, 0, 0, 8);
            tlpLeftHeader.Controls.Add(lblJsonInput, 0, 0);
            tlpLeftHeader.Controls.Add(flpLeftActions, 1, 0);

            lblJsonInput.AutoSize = true;
            lblJsonInput.Font = FluentTypography.Subtitle;
            lblJsonInput.Anchor = AnchorStyles.Left;
            lblJsonInput.Margin = new Padding(0, 4, 8, 4);
            lblJsonInput.Text = "Raw JSON";

            flpLeftActions.AutoSize = true;
            flpLeftActions.FlowDirection = FlowDirection.RightToLeft;
            flpLeftActions.Dock = DockStyle.Fill;
            flpLeftActions.Margin = new Padding(0);
            flpLeftActions.WrapContents = false;
            flpLeftActions.Controls.Add(btnClear);
            flpLeftActions.Controls.Add(btnFormat);
            flpLeftActions.Controls.Add(btnPaste);

            btnPaste.Appearance = FluentButtonAppearance.Primary;
            btnPaste.AutoSize = true;
            btnPaste.Margin = new Padding(4, 0, 0, 0);
            btnPaste.Text = "Paste";
            toolTip.SetToolTip(btnPaste, "Paste raw JSON from the clipboard");

            btnFormat.Appearance = FluentButtonAppearance.Secondary;
            btnFormat.AutoSize = true;
            btnFormat.Enabled = false;
            btnFormat.Margin = new Padding(4, 0, 0, 0);
            btnFormat.Text = "Pretty-Print";
            toolTip.SetToolTip(btnFormat, "Indent and format the JSON input for readability");

            btnClear.Appearance = FluentButtonAppearance.Subtle;
            btnClear.AutoSize = true;
            btnClear.Enabled = false;
            btnClear.Margin = new Padding(4, 0, 0, 0);
            btnClear.Text = "Clear";
            toolTip.SetToolTip(btnClear, "Clear the JSON input and selections");

            hostJsonInput.Dock = DockStyle.Fill;
            hostJsonInput.Margin = new Padding(0);
            hostJsonInput.Padding = new Padding(8, 6, 8, 6);
            hostJsonInput.WrapControl(txtJsonInput);

            txtJsonInput.AcceptsReturn = true;
            txtJsonInput.AcceptsTab = true;
            txtJsonInput.Font = FluentTypography.Code;
            txtJsonInput.MaxLength = 0;
            txtJsonInput.Multiline = true;
            txtJsonInput.PlaceholderText = "Paste or type raw JSON here...";
            txtJsonInput.ScrollBars = ScrollBars.Both;
            txtJsonInput.WordWrap = false;

            //
            // cardFields (Top-Right Card)
            //
            cardFields.Dock = DockStyle.Fill;
            cardFields.Padding = new Padding(12);
            cardFields.Controls.Add(tlpRight);

            tlpRight.ColumnCount = 1;
            tlpRight.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpRight.RowCount = 5;
            tlpRight.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpRight.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpRight.Dock = DockStyle.Fill;
            tlpRight.Controls.Add(tlpRightHeader, 0, 0);
            tlpRight.Controls.Add(hostFieldFilter, 0, 1);
            tlpRight.Controls.Add(pivotFieldView, 0, 2);
            tlpRight.Controls.Add(lblTreeHint, 0, 3);
            tlpRight.Controls.Add(pnlFieldViewHost, 0, 4);

            tlpRightHeader.AutoSize = true;
            tlpRightHeader.ColumnCount = 2;
            tlpRightHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpRightHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpRightHeader.RowCount = 1;
            tlpRightHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpRightHeader.Dock = DockStyle.Fill;
            tlpRightHeader.Margin = new Padding(0, 0, 0, 8);
            tlpRightHeader.Controls.Add(lblFieldsHeader, 0, 0);
            tlpRightHeader.Controls.Add(flpRightActions, 1, 0);

            lblFieldsHeader.AutoSize = true;
            lblFieldsHeader.Font = FluentTypography.Subtitle;
            lblFieldsHeader.Anchor = AnchorStyles.Left;
            lblFieldsHeader.Margin = new Padding(0, 4, 8, 4);
            lblFieldsHeader.Text = "Extract Fields";

            flpRightActions.AutoSize = true;
            flpRightActions.FlowDirection = FlowDirection.RightToLeft;
            flpRightActions.Dock = DockStyle.Fill;
            flpRightActions.Margin = new Padding(0);
            flpRightActions.WrapContents = false;
            flpRightActions.Controls.Add(btnClearChecks);
            flpRightActions.Controls.Add(btnCollapseAll);
            flpRightActions.Controls.Add(btnExpandAll);

            btnExpandAll.Appearance = FluentButtonAppearance.Subtle;
            btnExpandAll.AutoSize = true;
            btnExpandAll.Margin = new Padding(4, 0, 0, 0);
            btnExpandAll.Text = "Expand";

            btnCollapseAll.Appearance = FluentButtonAppearance.Subtle;
            btnCollapseAll.AutoSize = true;
            btnCollapseAll.Margin = new Padding(4, 0, 0, 0);
            btnCollapseAll.Text = "Collapse";

            btnClearChecks.Appearance = FluentButtonAppearance.Subtle;
            btnClearChecks.AutoSize = true;
            btnClearChecks.Enabled = false;
            btnClearChecks.Margin = new Padding(4, 0, 0, 0);
            btnClearChecks.Text = "Uncheck All";

            hostFieldFilter.Dock = DockStyle.Fill;
            hostFieldFilter.Height = 32;
            hostFieldFilter.Margin = new Padding(0, 0, 0, 6);
            hostFieldFilter.Padding = new Padding(8, 6, 8, 5);
            hostFieldFilter.WrapControl(txtFieldFilter);

            txtFieldFilter.Font = FluentTypography.Body;
            txtFieldFilter.PlaceholderText = "Filter fields by name, value, or path...";

            pivotFieldView.Dock = DockStyle.Fill;
            pivotFieldView.Height = 32;
            pivotFieldView.Margin = new Padding(0, 0, 0, 4);
            pivotFieldView.Items = ["Fields (Extract Values)", "JSON Tree"];

            lblTreeHint.AutoSize = true;
            lblTreeHint.Font = FluentTypography.Caption;
            lblTreeHint.Margin = new Padding(2, 2, 0, 6);
            lblTreeHint.Text = "Select any field or array to extract its values, or check multiple boxes to combine them.";

            pnlFieldViewHost.Dock = DockStyle.Fill;
            pnlFieldViewHost.Margin = new Padding(0);
            pnlFieldViewHost.Controls.Add(hostFieldsList);
            pnlFieldViewHost.Controls.Add(hostJsonTree);

            hostFieldsList.Dock = DockStyle.Fill;
            hostFieldsList.Padding = new Padding(2);
            hostFieldsList.ShowAccentFocusBar = false;
            hostFieldsList.WrapControl(lvFields);

            lvFields.CheckBoxes = true;
            lvFields.Columns.AddRange([colFieldName, colJqPath, colSampleValues]);
            lvFields.Font = FluentTypography.CodeSmall;
            lvFields.FullRowSelect = true;
            lvFields.GridLines = false;
            lvFields.HideSelection = false;
            lvFields.MultiSelect = false;
            lvFields.OwnerDraw = true;
            lvFields.UseCompatibleStateImageBehavior = false;
            lvFields.View = View.Details;

            colFieldName.Text = "Field";
            colFieldName.Width = 135;

            colJqPath.Text = "Path";
            colJqPath.Width = 180;

            colSampleValues.Text = "Value(s)";
            colSampleValues.Width = 235;

            hostJsonTree.Dock = DockStyle.Fill;
            hostJsonTree.Padding = new Padding(4);
            hostJsonTree.ShowAccentFocusBar = false;
            hostJsonTree.Visible = false;
            hostJsonTree.WrapControl(tvJsonFields);

            tvJsonFields.CheckBoxes = true;
            tvJsonFields.Font = FluentTypography.CodeSmall;
            tvJsonFields.FullRowSelect = true;
            tvJsonFields.HideSelection = false;
            tvJsonFields.ItemHeight = 24;
            tvJsonFields.ShowLines = false;
            tvJsonFields.ShowNodeToolTips = true;

            //
            // cardOutput (Bottom-Left Card — All 10 Targets)
            //
            cardOutput.Dock = DockStyle.Fill;
            cardOutput.Padding = new Padding(12);
            cardOutput.Controls.Add(tlpOutputLeft);

            tlpOutputLeft.ColumnCount = 1;
            tlpOutputLeft.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpOutputLeft.RowCount = 5;
            tlpOutputLeft.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpOutputLeft.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpOutputLeft.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpOutputLeft.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpOutputLeft.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpOutputLeft.Dock = DockStyle.Fill;
            tlpOutputLeft.Controls.Add(pivotOutput, 0, 0);
            tlpOutputLeft.Controls.Add(flpSharedOptions, 0, 1);
            tlpOutputLeft.Controls.Add(flpTargetOptions, 0, 2);
            tlpOutputLeft.Controls.Add(tlpOutputExprRow, 0, 3);
            tlpOutputLeft.Controls.Add(tlpOutputCodeRow, 0, 4);

            pivotOutput.Dock = DockStyle.Fill;
            pivotOutput.Height = 32;
            pivotOutput.Margin = new Padding(0, 0, 0, 8);
            pivotOutput.Items = ["jq", "Python", "PowerShell", "JSONPath", "JMESPath", "JS / TS", "C#", "SQL", "Go", "yq"];

            // Shared extraction options
            flpSharedOptions.AutoSize = true;
            flpSharedOptions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpSharedOptions.Dock = DockStyle.Fill;
            flpSharedOptions.Margin = new Padding(0, 0, 0, 4);
            flpSharedOptions.WrapContents = true;
            flpSharedOptions.Controls.Add(chkIterateArrays);
            flpSharedOptions.Controls.Add(lblFileName);
            flpSharedOptions.Controls.Add(hostFileName);
            flpSharedOptions.Controls.Add(lblMultiMode);
            flpSharedOptions.Controls.Add(cmbMultiMode);

            chkIterateArrays.Font = FluentTypography.Body;
            chkIterateArrays.Margin = new Padding(0, 2, 14, 2);
            chkIterateArrays.Text = "All array items ([])";
            toolTip.SetToolTip(chkIterateArrays, "Replace specific array indices like [0] with [] and unwrap array containers");

            lblFileName.AutoSize = true;
            lblFileName.Font = FluentTypography.Body;
            lblFileName.Margin = new Padding(0, 6, 6, 3);
            lblFileName.Text = "File:";

            hostFileName.Height = 28;
            hostFileName.Margin = new Padding(0, 1, 16, 1);
            hostFileName.Padding = new Padding(6, 4, 6, 4);
            hostFileName.Width = 120;
            hostFileName.WrapControl(txtFileName);

            txtFileName.Font = FluentTypography.Body;
            txtFileName.Text = "data.json";
            toolTip.SetToolTip(txtFileName, "Input filename used in generated file-based commands and scripts");

            lblMultiMode.AutoSize = true;
            lblMultiMode.Font = FluentTypography.Body;
            lblMultiMode.Margin = new Padding(0, 6, 6, 3);
            lblMultiMode.Text = "Multi-field:";

            cmbMultiMode.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMultiMode.FlatStyle = FlatStyle.Flat;
            cmbMultiMode.Font = FluentTypography.Body;
            cmbMultiMode.FormattingEnabled = true;
            cmbMultiMode.Margin = new Padding(0, 2, 0, 2);
            cmbMultiMode.Width = 152;
            toolTip.SetToolTip(cmbMultiMode, "How multiple checked fields are combined");

            // Target-specific options row
            flpTargetOptions.AutoSize = true;
            flpTargetOptions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            flpTargetOptions.Dock = DockStyle.Fill;
            flpTargetOptions.Margin = new Padding(0, 0, 0, 8);
            flpTargetOptions.WrapContents = true;
            flpTargetOptions.Controls.Add(chkTargetOpt1);
            flpTargetOptions.Controls.Add(chkTargetOpt2);
            flpTargetOptions.Controls.Add(lblTargetFormat);
            flpTargetOptions.Controls.Add(cmbTargetFormat);

            chkTargetOpt1.Font = FluentTypography.Body;
            chkTargetOpt1.Margin = new Padding(0, 2, 14, 2);
            chkTargetOpt1.Text = "Raw (-r)";

            chkTargetOpt2.Font = FluentTypography.Body;
            chkTargetOpt2.Margin = new Padding(0, 2, 16, 2);
            chkTargetOpt2.Text = "Compact (-c)";

            lblTargetFormat.AutoSize = true;
            lblTargetFormat.Font = FluentTypography.Body;
            lblTargetFormat.Margin = new Padding(0, 6, 6, 3);
            lblTargetFormat.Text = "Shell:";

            cmbTargetFormat.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTargetFormat.FlatStyle = FlatStyle.Flat;
            cmbTargetFormat.Font = FluentTypography.Body;
            cmbTargetFormat.FormattingEnabled = true;
            cmbTargetFormat.Margin = new Padding(0, 2, 0, 2);
            cmbTargetFormat.Width = 225;

            // Single-line Expression / Filter / Path row
            tlpOutputExprRow.AutoSize = true;
            tlpOutputExprRow.ColumnCount = 3;
            tlpOutputExprRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            tlpOutputExprRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpOutputExprRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            tlpOutputExprRow.RowCount = 1;
            tlpOutputExprRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpOutputExprRow.Dock = DockStyle.Fill;
            tlpOutputExprRow.Margin = new Padding(0, 0, 0, 8);
            tlpOutputExprRow.Controls.Add(lblOutputExpr, 0, 0);
            tlpOutputExprRow.Controls.Add(hostOutputExpr, 1, 0);
            tlpOutputExprRow.Controls.Add(btnCopyExpr, 2, 0);

            lblOutputExpr.AutoSize = true;
            lblOutputExpr.Font = FluentTypography.BodyStrong;
            lblOutputExpr.Anchor = AnchorStyles.Left;
            lblOutputExpr.Text = "jq Filter";

            hostOutputExpr.Dock = DockStyle.Fill;
            hostOutputExpr.Height = 32;
            hostOutputExpr.Margin = new Padding(0, 0, 8, 0);
            hostOutputExpr.Padding = new Padding(8, 6, 8, 5);
            hostOutputExpr.WrapControl(txtOutputExpr);

            txtOutputExpr.Font = FluentTypography.Code;
            txtOutputExpr.ReadOnly = true;

            btnCopyExpr.Appearance = FluentButtonAppearance.Secondary;
            btnCopyExpr.Dock = DockStyle.Fill;
            btnCopyExpr.Height = 32;
            btnCopyExpr.Margin = new Padding(0);
            btnCopyExpr.Text = "Copy Filter";

            // Multiline Command / Code / Query row
            tlpOutputCodeRow.ColumnCount = 3;
            tlpOutputCodeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            tlpOutputCodeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpOutputCodeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124F));
            tlpOutputCodeRow.RowCount = 1;
            tlpOutputCodeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpOutputCodeRow.Dock = DockStyle.Fill;
            tlpOutputCodeRow.Margin = new Padding(0);
            tlpOutputCodeRow.Controls.Add(lblOutputCode, 0, 0);
            tlpOutputCodeRow.Controls.Add(hostOutputCode, 1, 0);
            tlpOutputCodeRow.Controls.Add(btnCopyCode, 2, 0);

            lblOutputCode.AutoSize = true;
            lblOutputCode.Font = FluentTypography.BodyStrong;
            lblOutputCode.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lblOutputCode.Margin = new Padding(3, 7, 3, 0);
            lblOutputCode.Text = "jq Command";

            hostOutputCode.Dock = DockStyle.Fill;
            hostOutputCode.Margin = new Padding(0, 0, 8, 0);
            hostOutputCode.Padding = new Padding(8, 6, 8, 6);
            hostOutputCode.WrapControl(txtOutputCode);

            txtOutputCode.Font = FluentTypography.CodeSmall;
            txtOutputCode.Multiline = true;
            txtOutputCode.ReadOnly = true;
            txtOutputCode.ScrollBars = ScrollBars.Both;
            txtOutputCode.WordWrap = false;

            btnCopyCode.Appearance = FluentButtonAppearance.Primary;
            btnCopyCode.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            btnCopyCode.Height = 32;
            btnCopyCode.Margin = new Padding(0);
            btnCopyCode.Text = "Copy Command";

            //
            // cardPreview (Bottom-Right Card)
            //
            cardPreview.Dock = DockStyle.Fill;
            cardPreview.Padding = new Padding(12);
            cardPreview.Controls.Add(tlpPreview);

            tlpPreview.ColumnCount = 1;
            tlpPreview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpPreview.RowCount = 2;
            tlpPreview.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpPreview.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpPreview.Dock = DockStyle.Fill;
            tlpPreview.Margin = new Padding(0);
            tlpPreview.Controls.Add(lblPreviewHeader, 0, 0);
            tlpPreview.Controls.Add(hostPreview, 0, 1);

            lblPreviewHeader.AutoSize = true;
            lblPreviewHeader.Font = FluentTypography.Subtitle;
            lblPreviewHeader.Margin = new Padding(0, 2, 0, 8);
            lblPreviewHeader.Text = "Extracted Value Preview";

            hostPreview.Dock = DockStyle.Fill;
            hostPreview.Margin = new Padding(0);
            hostPreview.Padding = new Padding(8, 6, 8, 6);
            hostPreview.ShowAccentFocusBar = false;
            hostPreview.WrapControl(txtPreview);

            txtPreview.Font = FluentTypography.CodeSmall;
            txtPreview.Multiline = true;
            txtPreview.ReadOnly = true;
            txtPreview.ScrollBars = ScrollBars.Both;
            txtPreview.WordWrap = false;

            //
            // pnlStatusBar (Fluent 2 Status Strip)
            //
            pnlStatusBar.Dock = DockStyle.Bottom;
            pnlStatusBar.Height = 30;
            pnlStatusBar.Padding = new Padding(2, 6, 2, 0);
            pnlStatusBar.Controls.Add(lblStatusText);
            pnlStatusBar.Controls.Add(pillStatus);

            pillStatus.Dock = DockStyle.Left;
            pillStatus.Margin = new Padding(0, 1, 10, 0);

            lblStatusText.AutoEllipsis = true;
            lblStatusText.Dock = DockStyle.Fill;
            lblStatusText.Font = FluentTypography.Caption;
            lblStatusText.Padding = new Padding(10, 3, 0, 0);
            lblStatusText.Text = "Paste or type raw JSON to begin.";
            lblStatusText.TextAlign = ContentAlignment.MiddleLeft;

            //
            // Timers
            //
            parseDebounceTimer.Interval = 220;
            filterDebounceTimer.Interval = 180;
            copyFeedbackTimer.Interval = 1400;

            //
            // Form1
            //
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1240, 792);
            MinimumSize = new Size(920, 620);
            Font = FluentTypography.Body;
            KeyPreview = true;
            Padding = new Padding(12, 8, 12, 8);
            StartPosition = FormStartPosition.CenterScreen;
            Text = "JsonPick";
            Controls.Add(splitMain);
            Controls.Add(pnlAppHeader);
            Controls.Add(pnlStatusBar);

            splitMain.Panel1.ResumeLayout(false);
            splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
            splitMain.ResumeLayout(false);

            splitTop.Panel1.ResumeLayout(false);
            splitTop.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitTop).EndInit();
            splitTop.ResumeLayout(false);

            splitBottom.Panel1.ResumeLayout(false);
            splitBottom.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitBottom).EndInit();
            splitBottom.ResumeLayout(false);

            pnlAppHeader.ResumeLayout(false);
            pnlAppHeader.PerformLayout();
            flpBrand.ResumeLayout(false);
            flpBrand.PerformLayout();
            flpHeaderActions.ResumeLayout(false);
            flpHeaderActions.PerformLayout();
            cardJsonInput.ResumeLayout(false);
            tlpLeft.ResumeLayout(false);
            tlpLeft.PerformLayout();
            tlpLeftHeader.ResumeLayout(false);
            tlpLeftHeader.PerformLayout();
            flpLeftActions.ResumeLayout(false);
            flpLeftActions.PerformLayout();
            cardFields.ResumeLayout(false);
            tlpRight.ResumeLayout(false);
            tlpRight.PerformLayout();
            tlpRightHeader.ResumeLayout(false);
            tlpRightHeader.PerformLayout();
            flpRightActions.ResumeLayout(false);
            flpRightActions.PerformLayout();
            pnlFieldViewHost.ResumeLayout(false);
            cardOutput.ResumeLayout(false);
            tlpOutputLeft.ResumeLayout(false);
            tlpOutputLeft.PerformLayout();
            flpSharedOptions.ResumeLayout(false);
            flpSharedOptions.PerformLayout();
            flpTargetOptions.ResumeLayout(false);
            flpTargetOptions.PerformLayout();
            tlpOutputExprRow.ResumeLayout(false);
            tlpOutputExprRow.PerformLayout();
            tlpOutputCodeRow.ResumeLayout(false);
            tlpOutputCodeRow.PerformLayout();
            cardPreview.ResumeLayout(false);
            tlpPreview.ResumeLayout(false);
            tlpPreview.PerformLayout();
            pnlStatusBar.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion
    }
}
