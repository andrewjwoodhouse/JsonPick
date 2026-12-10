namespace JSONhelper
{
    public sealed class HelpForm : Form
    {
        private FluentPalette _palette;
        private readonly Panel _pnlHeader;
        private readonly Label _lblTitle;
        private readonly Label _lblSubtitle;
        private readonly FluentPivotBar _pivot;
        private readonly Panel _pnlScrollHost;
        private readonly FlowLayoutPanel _flpContent;
        private readonly Panel _pnlFooter;
        private readonly Label _lblFooterHint;
        private readonly FluentButton _btnClose;

        private readonly List<FluentCardPanel> _cards = [];
        private readonly List<Label> _primaryLabels = [];
        private readonly List<Label> _secondaryLabels = [];
        private readonly List<Label> _codeBlocks = [];

        public HelpForm(FluentPalette palette)
        {
            _palette = palette;

            Text = "JsonPick — Help";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(780, 620);
            MinimumSize = new Size(640, 480);
            Font = FluentTypography.Body;
            Padding = new Padding(16, 12, 16, 12);
            KeyPreview = true;
            MinimizeBox = false;

            // Header
            _pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52
            };

            _lblTitle = new Label
            {
                AutoSize = true,
                Font = FluentTypography.Title,
                Location = new Point(0, 0),
                Text = "JsonPick Help"
            };

            _lblSubtitle = new Label
            {
                AutoSize = true,
                Font = FluentTypography.Body,
                Location = new Point(1, 27),
                Text = "How to extract JSON values and generate queries or code across 10 targets"
            };

            _pnlHeader.Controls.Add(_lblTitle);
            _pnlHeader.Controls.Add(_lblSubtitle);

            // Pivot navigation
            _pivot = new FluentPivotBar
            {
                Dock = DockStyle.Top,
                Height = 34,
                Items = ["How to Use", "Use Cases", "CLI", "Tips & Shortcuts"]
            };
            _pivot.SelectedIndexChanged += (_, _) => RenderActiveSection();

            // Scrollable content area
            _pnlScrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(0, 10, 8, 10)
            };

            _flpContent = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Location = new Point(0, 10),
                Width = 720
            };
            _pnlScrollHost.Controls.Add(_flpContent);
            _pnlScrollHost.Resize += (_, _) => ResizeCardsToHost();

            // Footer
            _pnlFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                Padding = new Padding(0, 10, 0, 0)
            };

            _lblFooterHint = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Left,
                Font = FluentTypography.Caption,
                Padding = new Padding(0, 8, 0, 0),
                Text = "Tip: Press F1 anytime in JsonPick to open this guide, or Esc to close."
            };

            _btnClose = new FluentButton
            {
                Appearance = FluentButtonAppearance.Primary,
                Dock = DockStyle.Right,
                Text = "Close",
                Width = 96
            };
            _btnClose.Click += (_, _) => Close();

            _pnlFooter.Controls.Add(_lblFooterHint);
            _pnlFooter.Controls.Add(_btnClose);

            Controls.Add(_pnlScrollHost);
            Controls.Add(_pivot);
            Controls.Add(_pnlHeader);
            Controls.Add(_pnlFooter);

            CancelButton = _btnClose;

            RenderActiveSection();
            ApplyTheme(_palette);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            FluentNativeChrome.ApplyWindowChrome(this, _palette);
            FluentNativeChrome.ApplyNativeControlTheme(_pnlScrollHost, _palette.Mode);
        }

        public void ApplyTheme(FluentPalette palette)
        {
            _palette = palette;

            BackColor = palette.CanvasBackground;
            ForeColor = palette.TextPrimary;
            _pnlHeader.BackColor = palette.CanvasBackground;
            _pnlScrollHost.BackColor = palette.CanvasBackground;
            _flpContent.BackColor = palette.CanvasBackground;
            _pnlFooter.BackColor = palette.CanvasBackground;

            _lblTitle.ForeColor = palette.TextPrimary;
            _lblSubtitle.ForeColor = palette.TextSecondary;
            _lblFooterHint.ForeColor = palette.TextSecondary;

            _pivot.ApplyPalette(palette);
            _btnClose.ApplyPalette(palette);

            foreach (var card in _cards)
            {
                card.ApplyPalette(palette);
            }
            foreach (var lbl in _primaryLabels)
            {
                lbl.ForeColor = palette.TextPrimary;
            }
            foreach (var lbl in _secondaryLabels)
            {
                lbl.ForeColor = palette.TextSecondary;
            }
            foreach (var code in _codeBlocks)
            {
                code.BackColor = palette.SubtleSurface;
                code.ForeColor = palette.AccentText;
            }

            if (IsHandleCreated)
            {
                FluentNativeChrome.ApplyWindowChrome(this, palette);
                FluentNativeChrome.ApplyNativeControlTheme(_pnlScrollHost, palette.Mode);
            }
        }

        private void RenderActiveSection()
        {
            _flpContent.SuspendLayout();
            try
            {
                _flpContent.Controls.Clear();
                _cards.Clear();
                _primaryLabels.Clear();
                _secondaryLabels.Clear();
                _codeBlocks.Clear();

                switch (_pivot.SelectedIndex)
                {
                    case 0:
                        BuildHowToUseCards();
                        break;
                    case 1:
                        BuildUseCaseCards();
                        break;
                    case 2:
                        BuildCliCards();
                        break;
                    default:
                        BuildTipsAndShortcutsCards();
                        break;
                }

                ResizeCardsToHost();
                ApplyTheme(_palette);
            }
            finally
            {
                _flpContent.ResumeLayout(true);
            }

            _pnlScrollHost.AutoScrollPosition = Point.Empty;
        }

        private void BuildHowToUseCards()
        {
            AddHelpCard(
                "1. Paste or type raw JSON",
                "Click Paste to insert JSON from your clipboard, or type directly into the Raw JSON card. Click Pretty-Print to indent compact/minified JSON for easier reading. Syntax errors (with line and column numbers) appear live in the bottom status bar.",
                null);

            AddHelpCard(
                "2. Select field(s) or array values to extract",
                "• Fields (Extract Values) tab: Click any field name to immediately extract its values—including arrays like \"name\": [\"Alice\", \"Bob\", \"Charlie\"] (generates .name[]) or fields repeated across an array of objects (generates .users[].name).\r\n" +
                "• JSON Tree tab: Browse the full hierarchy, select a specific element like [0] or [1], or click the blue [*] (all items) node at the top of any array.\r\n" +
                "• Multi-field extraction: Check two or more checkboxes to extract multiple fields together.",
                null);

            AddHelpCard(
                "3. Choose your target language or query format",
                "Pick any of the 10 tabs in the bottom-left card: jq, Python, PowerShell, JSONPath, JMESPath, JS / TS, C#, SQL, Go, or yq. Customize options such as All array items ([]), Multi-field (Lines/Tuple, Array/List, Object/Dict), Safe/Null-safe access, Raw (-r), and input File name.",
                null);

            AddHelpCard(
                "4. Preview & copy",
                "Check Extracted Value Preview on the bottom-right to confirm you selected the exact data you want (evaluated locally—no external CLI tools required). Then copy either the short expression/path or the complete ready-to-run command/script.",
                null);
        }

        private void BuildUseCaseCards()
        {
            AddHelpCard(
                "Extract every item from a JSON array",
                "Given {\"name\": [\"Alice\", \"Bob\", \"Charlie\"]}, click \"name\" in the Fields list to extract all 3 names:",
                "jq:          jq -r '.name[]' data.json\r\n" +
                "Python:      data[\"name\"]\r\n" +
                "PowerShell:  $data.name\r\n" +
                "JSONPath:    $.name[*]");

            AddHelpCard(
                "Pull one field from every object in an API list",
                "When an API returns {\"users\": [{\"first-name\": \"Alice\"}, {\"first-name\": \"Bob\"}]}, click \"first-name\" to extract all values across the array:",
                "jq:          jq -r '.users[][\"first-name\"]' data.json\r\n" +
                "Python:      [user[\"first-name\"] for user in data[\"users\"]]\r\n" +
                "JS / TS:     data.users.map(user => user[\"first-name\"])\r\n" +
                "C#:          root[\"users\"]!.AsArray().Select(user => user[\"first-name\"])");

            AddHelpCard(
                "Extract multiple columns per item into structured objects",
                "Check both \"id\" and \"first-name\" under users[], then set Multi-field to Object / Dict:",
                "jq:          .users[] | {id: .id, \"first-name\": .[\"first-name\"]}\r\n" +
                "Python:      [{\"id\": user[\"id\"], \"first-name\": user[\"first-name\"]} for user in data[\"users\"]]\r\n" +
                "PowerShell:  $data.users | Select-Object id, 'first-name'\r\n" +
                "JMESPath:    users[].{id: id, \"first-name\": \"first-name\"}");

            AddHelpCard(
                "Build AWS CLI, Azure CLI, or kubectl queries",
                "Paste sample output from aws, az, or kubectl, pick the field(s) you need, and switch to JMESPath or JSONPath:",
                "AWS CLI:     aws <service> <command> --query 'users[].\"first-name\"' --output text\r\n" +
                "Azure CLI:   az <group> <command> --query 'users[].\"first-name\"' -o tsv\r\n" +
                "kubectl:     kubectl get <resource> -o jsonpath=\"{.users[*]['first-name']}\"");

            AddHelpCard(
                "Query JSON columns in SQL databases",
                "Paste a representative JSON payload from a database column, pick the fields, and switch to SQL to generate dialect-specific unnesting queries:",
                "PostgreSQL:  SELECT elem->>'first-name' AS \"first-name\" FROM my_table CROSS JOIN LATERAL jsonb_array_elements(payload->'users') AS elem;\r\n" +
                "SQL Server:  SELECT JSON_VALUE(item.[value], '$.\"first-name\"') AS [first-name] FROM my_table CROSS APPLY OPENJSON(payload, '$.users') AS item;\r\n" +
                "SQLite:      SELECT json_extract(item.value, '$.\"first-name\"') AS \"first-name\" FROM my_table, json_each(payload, '$.users') AS item;");

            AddHelpCard(
                "Flatten nested arrays & handle special characters safely",
                "Selecting \"roles\" inside users[].roles[] automatically flattens nested arrays and quotes keys containing hyphens, dots, spaces, or quotes:",
                "jq:          .users[].roles[]\r\n" +
                "Python:      [role for user in data[\"users\"] for role in user[\"roles\"]]\r\n" +
                "JS / TS:     data.users.flatMap(user => user.roles)\r\n" +
                "Go (gjson):  users.#.roles|@flatten");
        }

        private void BuildCliCards()
        {
            AddHelpCard(
                "Run JsonPick headlessly from PowerShell, CMD, or scripts",
                "Pass arguments to JSONhelper.exe to list fields or generate extraction queries/code directly to stdout—without opening the GUI. Run with --help to see every flag.",
                "JSONhelper.exe -i data.json --list-fields\r\n" +
                "JSONhelper.exe -i data.json -f name -t jq -r\r\n" +
                "JSONhelper.exe -i data.json -f first-name -t python --safe");

            AddHelpCard(
                "Pipe JSON via stdin or pass inline JSON",
                "You can pipe JSON from curl, aws, az, or Get-Content straight into JsonPick, or pass it with --json (-j):",
                "Get-Content data.json -Raw | JSONhelper.exe -f name -t powershell --mode expr\r\n" +
                "JSONhelper.exe -j '{\"name\":[\"Alice\",\"Bob\"]}' -f name -t jsonpath");

            AddHelpCard(
                "Output modes & multi-field extraction",
                "Choose --mode code (full command/script, default), expr (short expression/path), preview (extracted values), or all. Repeat -f for multiple fields:",
                "JSONhelper.exe -i users.json -f id -f first-name --multi object -t jmespath --jmespath-target aws\r\n" +
                "JSONhelper.exe -i users.json -f first-name -t sql --dialect sqlserver\r\n" +
                "JSONhelper.exe -i users.json -f first-name --mode preview");

            AddHelpCard(
                "Pre-load a file into the GUI",
                "Pass --gui with --input (or pass a single .json file path) to launch the JsonPick window with that file already loaded:",
                "JSONhelper.exe --gui -i data.json\r\n" +
                "JSONhelper.exe data.json");
        }

        private void BuildTipsAndShortcutsCards()
        {
            AddHelpCard(
                "Filtering large JSON payloads",
                "Type in the Filter box above the field list to search by field name, jq path, or sample value. Any fields you already checked stay selected even while temporarily hidden by your filter.",
                null);

            AddHelpCard(
                "Single index vs. all array elements",
                "By default, the Fields tab extracts all items across arrays ([]). If you only want one specific element (such as the first user), switch to JSON Tree and click [0] -> field. Checking All array items ([]) converts any selected index into [] and unwraps array containers.",
                null);

            AddHelpCard(
                "Missing or optional keys (Safe mode)",
                "When objects in an array have optional keys that don't appear on every item, JsonPick scans across elements to discover all keys. Enable Safe (.get()) in Python, Optional (?.) in JS / TS, or Null-safe (?.) in C# to avoid KeyError / NullReferenceException.",
                null);

            AddHelpCard(
                "Keyboard shortcuts & themes",
                "• F1 — Open Help\r\n" +
                "• Ctrl + A — Select all text inside Raw JSON\r\n" +
                "• Left / Right arrows — Switch focused pivot tabs\r\n" +
                "• Esc — Close this Help window\r\n" +
                "• Dark / Light button (top-right) — Switch Fluent 2 theme at any time",
                null);
        }

        private void AddHelpCard(string title, string description, string? codeExample)
        {
            var card = new FluentCardPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(14, 12, 14, 12)
            };

            var stack = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            var lblTitle = new Label
            {
                AutoSize = true,
                Font = FluentTypography.Subtitle,
                Margin = new Padding(0, 0, 0, 4),
                Text = title,
                UseMnemonic = false
            };

            var lblBody = new Label
            {
                AutoSize = true,
                Font = FluentTypography.Body,
                Margin = new Padding(0, 0, 0, codeExample is not null ? 8 : 0),
                Text = description,
                UseMnemonic = false
            };

            stack.Controls.Add(lblTitle);
            stack.Controls.Add(lblBody);

            _primaryLabels.Add(lblTitle);
            _secondaryLabels.Add(lblBody);

            if (codeExample is not null)
            {
                var lblCode = new Label
                {
                    AutoSize = true,
                    Font = FluentTypography.CodeSmall,
                    Margin = new Padding(0),
                    Padding = new Padding(10, 8, 10, 8),
                    Text = codeExample,
                    UseMnemonic = false
                };
                stack.Controls.Add(lblCode);
                _codeBlocks.Add(lblCode);
            }

            card.Controls.Add(stack);
            _cards.Add(card);
            _flpContent.Controls.Add(card);
        }

        private void ResizeCardsToHost()
        {
            int availableWidth = Math.Max(360, _pnlScrollHost.ClientSize.Width - 26);
            _flpContent.Width = availableWidth;
            int innerTextWidth = Math.Max(300, availableWidth - 32);

            foreach (var card in _cards)
            {
                card.MinimumSize = new Size(availableWidth, 0);
                card.MaximumSize = new Size(availableWidth, 0);

                if (card.Controls.Count > 0 && card.Controls[0] is FlowLayoutPanel stack)
                {
                    foreach (Control child in stack.Controls)
                    {
                        if (child is Label lbl)
                        {
                            lbl.MaximumSize = new Size(innerTextWidth, 0);
                            if (_codeBlocks.Contains(lbl))
                            {
                                lbl.MinimumSize = new Size(innerTextWidth, 0);
                            }
                        }
                    }
                }
            }
        }
    }
}

