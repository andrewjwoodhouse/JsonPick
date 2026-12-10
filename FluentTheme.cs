using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace JSONhelper
{
    public enum FluentThemeMode
    {
        Light,
        Dark
    }

    public sealed class FluentPalette
    {
        public required FluentThemeMode Mode { get; init; }

        // Surfaces (Fluent 2 Layers)
        public required Color CanvasBackground { get; init; }        // NeutralBackground2 (Mica canvas)
        public required Color CardBackground { get; init; }          // NeutralBackground1 (Elevated card)
        public required Color SubtleSurface { get; init; }           // NeutralBackground3 (Code / well)
        public required Color InputBackground { get; init; }
        public required Color ControlRest { get; init; }
        public required Color ControlHover { get; init; }
        public required Color ControlPressed { get; init; }
        public required Color SubtleHover { get; init; }
        public required Color SubtlePressed { get; init; }

        // Strokes
        public required Color CardStroke { get; init; }
        public required Color ControlStroke { get; init; }
        public required Color ControlBottomStroke { get; init; }
        public required Color Divider { get; init; }

        // Foregrounds
        public required Color TextPrimary { get; init; }
        public required Color TextSecondary { get; init; }
        public required Color TextTertiary { get; init; }
        public required Color TextDisabled { get; init; }

        // Brand Accent
        public required Color AccentPrimary { get; init; }
        public required Color AccentHover { get; init; }
        public required Color AccentPressed { get; init; }
        public required Color AccentForeground { get; init; }
        public required Color AccentText { get; init; }
        public required Color AccentSubtleFill { get; init; }

        // Semantic Status
        public required Color SuccessForeground { get; init; }
        public required Color SuccessBackground { get; init; }
        public required Color DangerForeground { get; init; }
        public required Color DangerBackground { get; init; }
        public required Color NeutralBadgeForeground { get; init; }
        public required Color NeutralBadgeBackground { get; init; }

        // Output code tints
        public required Color JqCodeBackground { get; init; }
        public required Color PythonCodeBackground { get; init; }

        public static FluentPalette Light { get; } = new()
        {
            Mode = FluentThemeMode.Light,
            CanvasBackground = Color.FromArgb(243, 243, 243),      // #F3F3F3
            CardBackground = Color.FromArgb(255, 255, 255),        // #FFFFFF
            SubtleSurface = Color.FromArgb(250, 250, 250),         // #FAFAFA
            InputBackground = Color.FromArgb(255, 255, 255),       // #FFFFFF
            ControlRest = Color.FromArgb(251, 251, 251),           // #FBFBFB
            ControlHover = Color.FromArgb(246, 246, 246),          // #F6F6F6
            ControlPressed = Color.FromArgb(239, 239, 239),        // #EFEFEF
            SubtleHover = Color.FromArgb(238, 238, 238),           // #EEEEEE
            SubtlePressed = Color.FromArgb(228, 228, 228),         // #E4E4E4

            CardStroke = Color.FromArgb(229, 229, 229),            // #E5E5E5
            ControlStroke = Color.FromArgb(209, 209, 209),         // #D1D1D1
            ControlBottomStroke = Color.FromArgb(182, 182, 182),   // #B6B6B6
            Divider = Color.FromArgb(234, 234, 234),               // #EAEAEA

            TextPrimary = Color.FromArgb(27, 27, 27),              // #1B1B1B
            TextSecondary = Color.FromArgb(92, 92, 92),            // #5C5C5C
            TextTertiary = Color.FromArgb(118, 118, 118),          // #767676
            TextDisabled = Color.FromArgb(160, 160, 160),          // #A0A0A0

            AccentPrimary = Color.FromArgb(0, 103, 192),           // #0067C0
            AccentHover = Color.FromArgb(25, 117, 197),            // #1975C5
            AccentPressed = Color.FromArgb(0, 90, 158),            // #005A9E
            AccentForeground = Color.FromArgb(255, 255, 255),      // #FFFFFF
            AccentText = Color.FromArgb(0, 95, 184),               // #005FB8
            AccentSubtleFill = Color.FromArgb(235, 243, 252),      // #EBF3FC

            SuccessForeground = Color.FromArgb(15, 123, 15),       // #0F7B0F
            SuccessBackground = Color.FromArgb(223, 246, 221),     // #DFF6DD
            DangerForeground = Color.FromArgb(196, 43, 28),        // #C42B1C
            DangerBackground = Color.FromArgb(253, 231, 233),      // #FDE7E9
            NeutralBadgeForeground = Color.FromArgb(92, 92, 92),
            NeutralBadgeBackground = Color.FromArgb(235, 235, 235),

            JqCodeBackground = Color.FromArgb(247, 250, 255),      // Subtle Fluent blue tint
            PythonCodeBackground = Color.FromArgb(247, 251, 248)   // Subtle Fluent green tint
        };

        public static FluentPalette Dark { get; } = new()
        {
            Mode = FluentThemeMode.Dark,
            CanvasBackground = Color.FromArgb(32, 32, 32),         // #202020
            CardBackground = Color.FromArgb(43, 43, 43),           // #2B2B2B
            SubtleSurface = Color.FromArgb(36, 36, 36),            // #242424
            InputBackground = Color.FromArgb(38, 38, 38),          // #262626
            ControlRest = Color.FromArgb(52, 52, 52),              // #343434
            ControlHover = Color.FromArgb(62, 62, 62),             // #3E3E3E
            ControlPressed = Color.FromArgb(44, 44, 44),           // #2C2C2C
            SubtleHover = Color.FromArgb(54, 54, 54),              // #363636
            SubtlePressed = Color.FromArgb(45, 45, 45),            // #2D2D2D

            CardStroke = Color.FromArgb(58, 58, 58),               // #3A3A3A
            ControlStroke = Color.FromArgb(72, 72, 72),            // #484848
            ControlBottomStroke = Color.FromArgb(92, 92, 92),      // #5C5C5C
            Divider = Color.FromArgb(54, 54, 54),                  // #363636

            TextPrimary = Color.FromArgb(255, 255, 255),           // #FFFFFF
            TextSecondary = Color.FromArgb(197, 197, 197),         // #C5C5C5
            TextTertiary = Color.FromArgb(154, 154, 154),          // #9A9A9A
            TextDisabled = Color.FromArgb(115, 115, 115),          // #737373

            AccentPrimary = Color.FromArgb(96, 205, 255),          // #60CDFF
            AccentHover = Color.FromArgb(87, 187, 233),            // #57BBE9
            AccentPressed = Color.FromArgb(77, 170, 214),          // #4DAAD6
            AccentForeground = Color.FromArgb(0, 0, 0),            // #000000
            AccentText = Color.FromArgb(96, 205, 255),             // #60CDFF
            AccentSubtleFill = Color.FromArgb(31, 58, 77),         // #1F3A4D

            SuccessForeground = Color.FromArgb(108, 203, 95),      // #6CCB5F
            SuccessBackground = Color.FromArgb(35, 59, 37),        // #233B25
            DangerForeground = Color.FromArgb(255, 153, 164),      // #FF99A4
            DangerBackground = Color.FromArgb(68, 39, 38),         // #442726
            NeutralBadgeForeground = Color.FromArgb(197, 197, 197),
            NeutralBadgeBackground = Color.FromArgb(56, 56, 56),

            JqCodeBackground = Color.FromArgb(34, 41, 49),
            PythonCodeBackground = Color.FromArgb(34, 45, 38)
        };
    }

    public static class FluentTypography
    {
        private static readonly HashSet<string> InstalledFonts = LoadInstalledFontNames();

        public static string UiFontFamily { get; } = ResolveFont("Segoe UI Variable Text", "Segoe UI");
        public static string DisplayFontFamily { get; } = ResolveFont("Segoe UI Variable Display", "Segoe UI");
        public static string MonoFontFamily { get; } = ResolveFont("Cascadia Mono", "Cascadia Code", "Consolas", "Courier New");

        public static Font Title { get; } = new(DisplayFontFamily, 13.5F, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Subtitle { get; } = new(UiFontFamily, 10F, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Body { get; } = new(UiFontFamily, 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        public static Font BodyStrong { get; } = new(UiFontFamily, 9.5F, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Caption { get; } = new(UiFontFamily, 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        public static Font CaptionStrong { get; } = new(UiFontFamily, 8.5F, FontStyle.Bold, GraphicsUnit.Point);
        public static Font Code { get; } = new(MonoFontFamily, 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        public static Font CodeSmall { get; } = new(MonoFontFamily, 9F, FontStyle.Regular, GraphicsUnit.Point);

        private static HashSet<string> LoadInstalledFontNames()
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var collection = new InstalledFontCollection();
                foreach (var family in collection.Families)
                {
                    set.Add(family.Name);
                }
            }
            catch
            {
                // Fallback safely if font enumeration fails
            }
            return set;
        }

        private static string ResolveFont(params string[] candidates)
        {
            foreach (string name in candidates)
            {
                if (InstalledFonts.Contains(name))
                {
                    return name;
                }
            }
            return candidates[^1];
        }
    }

    public static class FluentNativeChrome
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaWindowCornerPreference = 33;
        private const int DwmwaCaptionColor = 35;
        private const int DwmwcpRound = 2;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string? pszSubAppName, string? pszSubIdList);

        public static FluentThemeMode DetectSystemTheme()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    writable: false);
                if (key?.GetValue("AppsUseLightTheme") is int value)
                {
                    return value == 0 ? FluentThemeMode.Dark : FluentThemeMode.Light;
                }
            }
            catch
            {
                // Default cleanly to Light if registry is inaccessible
            }

            return FluentThemeMode.Light;
        }

        public static void ApplyWindowChrome(Form form, FluentPalette palette)
        {
            if (!form.IsHandleCreated)
            {
                return;
            }

            try
            {
                int dark = palette.Mode == FluentThemeMode.Dark ? 1 : 0;
                _ = DwmSetWindowAttribute(form.Handle, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));

                int round = DwmwcpRound;
                _ = DwmSetWindowAttribute(form.Handle, DwmwaWindowCornerPreference, ref round, sizeof(int));

                // COLORREF is 0x00BBGGRR
                Color caption = palette.CanvasBackground;
                int colorRef = caption.R | (caption.G << 8) | (caption.B << 16);
                _ = DwmSetWindowAttribute(form.Handle, DwmwaCaptionColor, ref colorRef, sizeof(int));
            }
            catch
            {
                // Safe no-op on older Windows versions
            }
        }

        public static void ApplyNativeControlTheme(Control control, FluentThemeMode mode)
        {
            if (!control.IsHandleCreated)
            {
                return;
            }

            try
            {
                string themeName = control is ComboBox
                    ? (mode == FluentThemeMode.Dark ? "DarkMode_CFD" : "CFD")
                    : (mode == FluentThemeMode.Dark ? "DarkMode_Explorer" : "Explorer");
                _ = SetWindowTheme(control.Handle, themeName, null);
            }
            catch
            {
                // Ignore if unavailable
            }
        }
    }
}
