using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace JSONhelper
{
    public enum FluentButtonAppearance
    {
        Secondary,
        Primary,
        Subtle
    }

    public enum FluentBadgeKind
    {
        Neutral,
        Success,
        Danger
    }

    internal static class FluentDrawing
    {
        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Max(0, Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height)));
            if (d <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public sealed class FluentCardPanel : Panel
    {
        private FluentPalette _palette = FluentPalette.Light;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CornerRadius { get; set; } = 8;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool UseSubtleSurface { get; set; }

        public FluentCardPanel()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            Padding = new Padding(12);
        }

        public void ApplyPalette(FluentPalette palette)
        {
            _palette = palette;
            BackColor = UseSubtleSurface ? palette.SubtleSurface : palette.CardBackground;
            ForeColor = palette.TextPrimary;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Fill outer corners with parent's background so rounded corners are crisp
            Color outerColor = Parent?.BackColor ?? _palette.CanvasBackground;
            using var outerBrush = new SolidBrush(outerColor);
            e.Graphics.FillRectangle(outerBrush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using var path = FluentDrawing.CreateRoundedRect(rect, CornerRadius);
            Color fill = UseSubtleSurface ? _palette.SubtleSurface : _palette.CardBackground;

            using var fillBrush = new SolidBrush(fill);
            g.FillPath(fillBrush, path);

            using var strokePen = new Pen(_palette.CardStroke, 1f);
            g.DrawPath(strokePen, path);
        }
    }

    public sealed class FluentButton : Button
    {
        private FluentPalette _palette = FluentPalette.Light;
        private FluentButtonAppearance _appearance = FluentButtonAppearance.Secondary;
        private bool _isHovered;
        private bool _isPressed;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentButtonAppearance Appearance
        {
            get => _appearance;
            set
            {
                _appearance = value;
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CornerRadius { get; set; } = 4;

        public FluentButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = FluentTypography.Body;
            Height = 30;
            Padding = new Padding(10, 4, 10, 4);
        }

        public void ApplyPalette(FluentPalette palette)
        {
            _palette = palette;
            Invalidate();
        }

        public override Size GetPreferredSize(Size proposedSize)
        {
            var textSize = TextRenderer.MeasureText(Text, Font);
            int width = Math.Max(MinimumSize.Width, textSize.Width + Padding.Horizontal + 8);
            int height = Math.Max(MinimumSize.Height > 0 ? MinimumSize.Height : 30, textSize.Height + Padding.Vertical + 2);
            return new Size(width, height);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _isPressed = false;
            Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentBack = Parent?.BackColor ?? _palette.CardBackground;
            using (var bgBrush = new SolidBrush(parentBack))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
            }

            Color fillColor;
            Color textColor;
            Color? strokeColor = null;
            Color? bottomStrokeColor = null;

            if (!Enabled)
            {
                fillColor = _appearance == FluentButtonAppearance.Subtle
                    ? parentBack
                    : _palette.SubtleSurface;
                textColor = _palette.TextDisabled;
                if (_appearance != FluentButtonAppearance.Subtle)
                {
                    strokeColor = _palette.Divider;
                }
            }
            else if (_appearance == FluentButtonAppearance.Primary)
            {
                fillColor = _isPressed
                    ? _palette.AccentPressed
                    : _isHovered
                        ? _palette.AccentHover
                        : _palette.AccentPrimary;
                textColor = _palette.AccentForeground;
            }
            else if (_appearance == FluentButtonAppearance.Subtle)
            {
                fillColor = _isPressed
                    ? _palette.SubtlePressed
                    : _isHovered
                        ? _palette.SubtleHover
                        : parentBack;
                textColor = _palette.TextPrimary;
            }
            else
            {
                fillColor = _isPressed
                    ? _palette.ControlPressed
                    : _isHovered
                        ? _palette.ControlHover
                        : _palette.ControlRest;
                textColor = _palette.TextPrimary;
                strokeColor = _palette.ControlStroke;
                bottomStrokeColor = _isPressed ? _palette.ControlStroke : _palette.ControlBottomStroke;
            }

            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using var path = FluentDrawing.CreateRoundedRect(rect, CornerRadius);

            using (var fillBrush = new SolidBrush(fillColor))
            {
                g.FillPath(fillBrush, path);
            }

            if (strokeColor.HasValue)
            {
                using var borderPen = new Pen(strokeColor.Value, 1f);
                g.DrawPath(borderPen, path);
            }

            if (bottomStrokeColor.HasValue)
            {
                using var bottomPen = new Pen(bottomStrokeColor.Value, 1f);
                g.DrawLine(bottomPen, CornerRadius, Height - 1f, Width - CornerRadius, Height - 1f);
            }

            if (Focused && ShowFocusCues)
            {
                var focusRect = new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f);
                using var focusPath = FluentDrawing.CreateRoundedRect(focusRect, Math.Max(2, CornerRadius - 1));
                using var focusPen = new Pen(_appearance == FluentButtonAppearance.Primary ? _palette.AccentForeground : _palette.AccentPrimary, 1f);
                g.DrawPath(focusPen, focusPath);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    public sealed class FluentPivotBar : Control
    {
        private FluentPalette _palette = FluentPalette.Light;
        private string[] _items = [];
        private Rectangle[] _itemBounds = [];
        private int _selectedIndex;
        private int _hoveredIndex = -1;

        public event EventHandler? SelectedIndexChanged;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string[] Items
        {
            get => _items;
            set
            {
                _items = value ?? [];
                if (_selectedIndex >= _items.Length)
                {
                    _selectedIndex = Math.Max(0, _items.Length - 1);
                }
                RecalculateBounds();
                Invalidate();
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                if (value < 0 || value >= _items.Length || value == _selectedIndex)
                {
                    return;
                }
                _selectedIndex = value;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public FluentPivotBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.UserPaint,
                true);
            Height = 34;
            Cursor = Cursors.Hand;
            Font = FluentTypography.Body;
        }

        public void ApplyPalette(FluentPalette palette)
        {
            _palette = palette;
            BackColor = palette.CardBackground;
            Invalidate();
        }

        private const int RowHeight = 32;

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RecalculateBounds();
        }

        private void RecalculateBounds()
        {
            _itemBounds = new Rectangle[_items.Length];
            int maxWidth = Math.Max(120, Width);
            int horizontalPad = _items.Length > 5 ? 16 : 24;
            int x = 0;
            int y = 0;

            for (int i = 0; i < _items.Length; i++)
            {
                var size = TextRenderer.MeasureText(_items[i], FluentTypography.BodyStrong);
                int w = size.Width + horizontalPad;
                if (x > 0 && x + w > maxWidth)
                {
                    x = 0;
                    y += RowHeight;
                }
                _itemBounds[i] = new Rectangle(x, y, w, RowHeight - 2);
                x += w + 2;
            }

            int desiredHeight = Math.Max(RowHeight, y + RowHeight);
            if (Height != desiredHeight)
            {
                Height = desiredHeight;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hit = HitTest(e.Location);
            if (hit != _hoveredIndex)
            {
                _hoveredIndex = hit;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int hit = HitTest(e.Location);
                if (hit >= 0)
                {
                    SelectedIndex = hit;
                }
            }
            base.OnMouseDown(e);
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Right && _selectedIndex < _items.Length - 1)
            {
                SelectedIndex++;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Left && _selectedIndex > 0)
            {
                SelectedIndex--;
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        private int HitTest(Point pt)
        {
            for (int i = 0; i < _itemBounds.Length; i++)
            {
                if (_itemBounds[i].Contains(pt))
                {
                    return i;
                }
            }
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Parent?.BackColor ?? _palette.CardBackground;
            using (var bgBrush = new SolidBrush(bg))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
            }

            // Bottom subtle divider line across the full pivot strip
            using (var divPen = new Pen(_palette.Divider, 1f))
            {
                g.DrawLine(divPen, 0, Height - 1, Width, Height - 1);
            }

            if (_itemBounds.Length != _items.Length)
            {
                RecalculateBounds();
            }

            for (int i = 0; i < _items.Length; i++)
            {
                bool isSelected = i == _selectedIndex;
                bool isHovered = i == _hoveredIndex;
                var rect = _itemBounds[i];
                var pillRect = new RectangleF(rect.X, rect.Y + 2, rect.Width, rect.Height - 6);

                if (isHovered && !isSelected)
                {
                    using var hoverPath = FluentDrawing.CreateRoundedRect(pillRect, 4);
                    using var hoverBrush = new SolidBrush(_palette.SubtleHover);
                    g.FillPath(hoverBrush, hoverPath);
                }
                else if (isSelected && isHovered)
                {
                    using var hoverPath = FluentDrawing.CreateRoundedRect(pillRect, 4);
                    using var hoverBrush = new SolidBrush(_palette.AccentSubtleFill);
                    g.FillPath(hoverBrush, hoverPath);
                }

                var font = isSelected ? FluentTypography.BodyStrong : FluentTypography.Body;
                var fg = isSelected ? _palette.TextPrimary : _palette.TextSecondary;
                var textRect = new Rectangle(rect.X, rect.Y, rect.Width, rect.Height - 4);

                TextRenderer.DrawText(
                    g,
                    _items[i],
                    font,
                    textRect,
                    fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                // Fluent 2 signature 3px rounded brand accent underline indicator
                if (isSelected)
                {
                    float barWidth = Math.Max(14, rect.Width - 14);
                    float barX = rect.X + (rect.Width - barWidth) / 2f;
                    var barRect = new RectangleF(barX, rect.Bottom - 2.5f, barWidth, 3f);
                    using var barPath = FluentDrawing.CreateRoundedRect(barRect, 1.5f);
                    using var accentBrush = new SolidBrush(_palette.AccentPrimary);
                    g.FillPath(accentBrush, barPath);
                }
            }
        }
    }

    public sealed class FluentInputHost : Panel
    {
        private FluentPalette _palette = FluentPalette.Light;
        private bool _childFocused;
        private Color? _surfaceOverride;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int CornerRadius { get; set; } = 4;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ShowAccentFocusBar { get; set; } = true;

        public FluentInputHost()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            Padding = new Padding(8, 5, 8, 6);
        }

        public void WrapControl(Control child)
        {
            child.Dock = DockStyle.Fill;
            if (child is TextBox tb)
            {
                tb.BorderStyle = BorderStyle.None;
            }
            else if (child is TreeView tv)
            {
                tv.BorderStyle = BorderStyle.None;
            }
            else if (child is ListView lv)
            {
                lv.BorderStyle = BorderStyle.None;
            }

            child.GotFocus += (_, _) =>
            {
                _childFocused = true;
                Invalidate();
            };
            child.LostFocus += (_, _) =>
            {
                _childFocused = false;
                Invalidate();
            };

            Controls.Add(child);
        }

        public void ApplyPalette(FluentPalette palette, Color? surfaceOverride = null)
        {
            _palette = palette;
            _surfaceOverride = surfaceOverride;
            Color fill = surfaceOverride ?? palette.InputBackground;
            BackColor = fill;

            foreach (Control child in Controls)
            {
                child.BackColor = fill;
                child.ForeColor = palette.TextPrimary;
            }

            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color outerColor = Parent?.BackColor ?? _palette.CardBackground;
            using var brush = new SolidBrush(outerColor);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using var path = FluentDrawing.CreateRoundedRect(rect, CornerRadius);
            Color fill = _surfaceOverride ?? _palette.InputBackground;

            using (var fillBrush = new SolidBrush(fill))
            {
                g.FillPath(fillBrush, path);
            }

            using (var strokePen = new Pen(_palette.ControlStroke, 1f))
            {
                g.DrawPath(strokePen, path);
            }

            // Fluent 2 bottom border / 2px accent focus indicator
            if (_childFocused && ShowAccentFocusBar)
            {
                using var accentPen = new Pen(_palette.AccentPrimary, 2f);
                g.DrawLine(accentPen, CornerRadius, Height - 1.5f, Width - CornerRadius, Height - 1.5f);
            }
            else
            {
                using var bottomPen = new Pen(_palette.ControlBottomStroke, 1f);
                g.DrawLine(bottomPen, CornerRadius, Height - 1f, Width - CornerRadius, Height - 1f);
            }
        }
    }

    public sealed class FluentStatusPill : Control
    {
        private FluentPalette _palette = FluentPalette.Light;
        private FluentBadgeKind _kind = FluentBadgeKind.Neutral;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public FluentBadgeKind Kind
        {
            get => _kind;
            set
            {
                _kind = value;
                Invalidate();
            }
        }

        public FluentStatusPill()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            Font = FluentTypography.CaptionStrong;
            Height = 22;
            Text = "Ready";
            UpdateWidth();
        }

        public void SetState(string text, FluentBadgeKind kind)
        {
            Text = text;
            _kind = kind;
            UpdateWidth();
            Invalidate();
        }

        public void ApplyPalette(FluentPalette palette)
        {
            _palette = palette;
            Invalidate();
        }

        private void UpdateWidth()
        {
            var size = TextRenderer.MeasureText(Text, Font);
            Width = Math.Max(68, size.Width + 18);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color outer = Parent?.BackColor ?? _palette.CanvasBackground;
            using (var bg = new SolidBrush(outer))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            (Color fill, Color fg) = _kind switch
            {
                FluentBadgeKind.Success => (_palette.SuccessBackground, _palette.SuccessForeground),
                FluentBadgeKind.Danger => (_palette.DangerBackground, _palette.DangerForeground),
                _ => (_palette.NeutralBadgeBackground, _palette.NeutralBadgeForeground)
            };

            var rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using var path = FluentDrawing.CreateRoundedRect(rect, Height / 2f);
            using (var fillBrush = new SolidBrush(fill))
            {
                g.FillPath(fillBrush, path);
            }

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                ClientRectangle,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    public sealed class FluentCheckBox : CheckBox
    {
        private FluentPalette _palette = FluentPalette.Light;
        private bool _isHovered;

        public FluentCheckBox()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.UserPaint,
                true);
            Cursor = Cursors.Hand;
            Font = FluentTypography.Body;
            AutoSize = false;
            Height = 26;
        }

        public void ApplyPalette(FluentPalette palette)
        {
            _palette = palette;
            BackColor = palette.CardBackground;
            ForeColor = palette.TextPrimary;
            UpdatePreferredWidth();
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            UpdatePreferredWidth();
        }

        private void UpdatePreferredWidth()
        {
            var textSize = TextRenderer.MeasureText(Text, Font);
            Width = 24 + textSize.Width + 6;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            var g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Parent?.BackColor ?? _palette.CardBackground;
            using (var bgBrush = new SolidBrush(bg))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
            }

            int boxSize = 16;
            int boxX = 1;
            int boxY = (Height - boxSize) / 2;
            var boxRect = new RectangleF(boxX, boxY, boxSize, boxSize);

            using var boxPath = FluentDrawing.CreateRoundedRect(boxRect, 3.5f);

            if (Checked)
            {
                Color fill = !Enabled
                    ? _palette.ControlStroke
                    : _isHovered
                        ? _palette.AccentHover
                        : _palette.AccentPrimary;
                using var fillBrush = new SolidBrush(fill);
                g.FillPath(fillBrush, boxPath);

                using var checkPen = new Pen(_palette.AccentForeground, 1.8f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                g.DrawLines(checkPen,
                [
                    new PointF(boxX + 3.4f, boxY + 8.0f),
                    new PointF(boxX + 6.6f, boxY + 11.2f),
                    new PointF(boxX + 12.4f, boxY + 4.8f)
                ]);
            }
            else
            {
                Color fill = _isHovered ? _palette.ControlHover : _palette.InputBackground;
                using var fillBrush = new SolidBrush(fill);
                g.FillPath(fillBrush, boxPath);

                Color border = _isHovered ? _palette.TextSecondary : _palette.ControlBottomStroke;
                using var borderPen = new Pen(border, 1f);
                g.DrawPath(borderPen, boxPath);
            }

            var textRect = new Rectangle(boxX + boxSize + 7, 0, Math.Max(0, Width - (boxX + boxSize + 7)), Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                Enabled ? _palette.TextPrimary : _palette.TextDisabled,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        }
    }
}
