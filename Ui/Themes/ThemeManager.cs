using System;
using System.Windows;
using MaterialDesignColors;
using MaterialDesignThemes.Wpf;

namespace Ui.Themes
{
    public static class ThemeManager
    {
        public enum ThemeMode { Light, Dark }

        private static ThemeMode _currentTheme = ThemeMode.Light;
        public static ThemeMode CurrentTheme => _currentTheme;
        public static bool IsDarkMode => _currentTheme == ThemeMode.Dark;

        public static event Action<ThemeMode>? ThemeChanged;
        public static event Action<double>? FontScaleChanged;

        private static double _currentFontScale = 1.0;
        public static double CurrentFontScale => _currentFontScale;

        private static readonly Dictionary<string, double> FontBaseSizes = new()
        {
            ["FontSizeTiny"] = 9,
            ["FontSizeCaption"] = 10,
            ["FontSizeSmall"] = 11,
            ["FontSizeBody"] = 12,
            ["FontSizeInput"] = 13,
            ["FontSizeMedium"] = 14,
            ["FontSizeLarge"] = 15,
            ["FontSizeSubtitle"] = 16,
            ["FontSizeTitle"] = 18,
            ["FontSizeNumericLarge"] = 22,
            ["FontSizeHeadline"] = 26,
            ["FontSizeDisplay"] = 36,
        };

        private const string LightColorsUri = "Themes/Colors.Light.xaml";
        private const string DarkColorsUri  = "Themes/Colors.Dark.xaml";

        public static void Initialize(ThemeMode initialMode = ThemeMode.Light)
        {
            var app = Application.Current;
            if (app == null) return;

            // Replace BundledTheme XAML with programmatic version
            LoadBundledTheme(initialMode);

            ApplyTheme(initialMode);

            ApplyFontScale(1.0);
        }

        public static void ApplyTheme(ThemeMode mode)
        {
            var app = Application.Current;
            if (app == null) return;

            _currentTheme = mode;
            string uri = mode == ThemeMode.Light ? LightColorsUri : DarkColorsUri;

            // Remove existing custom color dictionary
            ResourceDictionary? oldColors = null;
            foreach (var dict in app.Resources.MergedDictionaries)
            {
                if (dict.Source != null &&
                    (dict.Source.OriginalString.Contains("Colors.Light") ||
                     dict.Source.OriginalString.Contains("Colors.Dark")))
                {
                    oldColors = dict;
                    break;
                }
            }
            if (oldColors != null)
                app.Resources.MergedDictionaries.Remove(oldColors);

            // Insert new color dictionary after the MDIX defaults
            var newColors = new ResourceDictionary { Source = new Uri(uri, UriKind.Relative) };
            int insertIdx = 2; // After BundledTheme(0) + MD3.Defaults(1)
            for (int i = 0; i < app.Resources.MergedDictionaries.Count; i++)
            {
                var src = app.Resources.MergedDictionaries[i].Source?.OriginalString ?? "";
                if (src.Contains("MaterialDesign3.Defaults"))
                {
                    insertIdx = i + 1;
                    break;
                }
            }
            app.Resources.MergedDictionaries.Insert(insertIdx, newColors);

            UpdateMaterialDesignTheme(mode);
            ThemeChanged?.Invoke(mode);
        }

        public static void ToggleTheme()
        {
            ApplyTheme(_currentTheme == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light);
        }

        private static void UpdateMaterialDesignTheme(ThemeMode mode)
        {
            try
            {
                var paletteHelper = new PaletteHelper();
                var theme = paletteHelper.GetTheme();
                theme.SetBaseTheme(mode == ThemeMode.Dark ? BaseTheme.Dark : BaseTheme.Light);
                paletteHelper.SetTheme(theme);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ThemeManager] PaletteHelper error: {ex.Message}");
            }
        }

        public static void ApplyFontScale(double scale)
        {
            scale = Math.Clamp(scale, 0.5, 2.0);
            _currentFontScale = scale;
            var app = Application.Current;
            if (app == null) return;

            app.Resources["FontScale"] = scale;

            foreach (var kvp in FontBaseSizes)
            {
                app.Resources[kvp.Key] = Math.Round(kvp.Value * scale, 1);
            }

            FontScaleChanged?.Invoke(scale);
        }

        private static void LoadBundledTheme(ThemeMode mode)
        {
            var app = Application.Current;
            if (app == null) return;

            // Remove any existing BundledTheme from XAML
            ResourceDictionary? existingBundled = null;
            foreach (var dict in app.Resources.MergedDictionaries)
            {
                if (dict.Source != null && dict.Source.OriginalString.Contains("BundledTheme"))
                {
                    existingBundled = dict;
                    break;
                }
            }
            if (existingBundled != null)
                app.Resources.MergedDictionaries.Remove(existingBundled);

            // Insert programmatic BundledTheme at position 0
            var bundled = new BundledTheme
            {
                BaseTheme = mode == ThemeMode.Dark ? BaseTheme.Dark : BaseTheme.Light,
                PrimaryColor = PrimaryColor.Blue,
                SecondaryColor = SecondaryColor.Cyan
            };
            app.Resources.MergedDictionaries.Insert(0, bundled);
        }
    }
}
