using System;
using System.Windows;
using MaterialDesignColors;
using MaterialDesignThemes.Wpf;

namespace Ui.Themes
{
    /// <summary>
    /// مدير السمات (Theme Manager) — فئة ثابتة مسؤولة عن إدارة مظهر التطبيق بالكامل.
    /// المهام الرئيسية:
    /// 1. التبديل بين السمة الفاتحة (Light) والداكنة (Dark): يستبدل قاموس الألوان المخصص
    ///    (Colors.Light.xaml / Colors.Dark.xaml) ويحدّث سمة MaterialDesign الأساسية.
    /// 2. تحميل BundledTheme برمجياً مع الألوان الأساسية (Blue, Cyan).
    /// 3. تطبيق تحجيم الخط (Font Scaling) ديناميكياً: يضرب جميع أحجام الخطوط الأساسية
    ///    (من FontSizeTiny = 9 إلى FontSizeDisplay = 36) في مقياس الخط الحالي (0.5 إلى 2.0).
    /// 4. إطلاق حدثين (ThemeChanged, FontScaleChanged) لإعلام المكونات الأخرى بتغير السمة أو الخط.
    /// يستخدم MaterialDesignColors و MaterialDesignThemes.Wpf لتطبيق السمات.
    /// </summary>
    public static class ThemeManager
    {
        /// <summary>
        /// يُمثّل أنواع السمات المتاحة في التطبيق: فاتحة (Light — خلفية بيضاء/نصوص داكنة)
        /// وداكنة (Dark — خلفية داكنة/نصوص فاتحة). يُستخدم في جميع دوال ThemeManager
        /// لتحديد السمة المطلوب تطبيقها أو الاستعلام عن السمة الحالية.
        /// </summary>
        public enum ThemeMode { Light, Dark }

        private static ThemeMode _currentTheme = ThemeMode.Light;
        /// <summary>
        /// تُرجِع السمة الحالية المُطبّقة في التطبيق (فاتحة أو داكنة).
        /// تُستخدم من قبل مكونات الواجهة (مثل MainWindow) لمعرفة السمة النشطة
        /// وتحديث الأيقونات أو الألوان بناءً عليها.
        /// مثال: var mode = ThemeManager.CurrentTheme;
        /// </summary>
        public static ThemeMode CurrentTheme => _currentTheme;
        /// <summary>
        /// تُرجِع true إذا كانت السمة الحالية هي الداكنة، و false إذا كانت فاتحة.
        /// اختصار مناسب للتحقق من السمة دون مقارنة القيم.
        /// مثال: if (ThemeManager.IsDarkMode) { ... }
        /// </summary>
        public static bool IsDarkMode => _currentTheme == ThemeMode.Dark;

        /// <summary>
        /// حدث (Event) يُستدعى بعد تغيير السمة (فاتحة/داكنة).
        /// المشتركون (Subscribers) — مثل صفحات التطبيق — يستمعون لهذا الحدث
        /// لتحديث ألوان عناصرهم يدوياً إذا لزم الأمر.
        /// قيمة المَعلم (ThemeMode) هي السمة الجديدة المُطبّقة.
        /// مثال: ThemeManager.ThemeChanged += mode => { UpdateColors(mode); };
        /// </summary>
        public static event Action<ThemeMode>? ThemeChanged;
        /// <summary>
        /// حدث (Event) يُستدعى بعد تغيير مقياس الخط (تكبير/تصغير).
        /// المشتركون — مثل صفحات التطبيق — يستمعون لهذا الحدث لتحديث
        /// أحجام الخطوط في العناصر المخصصة.
        /// قيمة المَعلم (double) هي مقياس الخط الجديد (مثلاً 1.2).
        /// مثال: ThemeManager.FontScaleChanged += scale => { AdjustFonts(scale); };
        /// </summary>
        public static event Action<double>? FontScaleChanged;

        private static double _currentFontScale = 1.0;
        /// <summary>
        /// مقياس الخط الحالي المُطبّق في التطبيق.
        /// القيمة الافتراضية: 1.0 (100% — حجم الخط الأساسي).
        /// النطاق المسموح: 0.5 (50%) إلى 2.0 (200%).
        /// يتم ضرب جميع أحجام الخطوط الأساسية في هذه القيمة ديناميكياً.
        /// تُستخدم من قبل MainWindow لعرض النسبة المئوية الحالية.
        /// </summary>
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

        /// <summary>
        /// تهيئة مدير السمات — تُستدعى مرة واحدة عند بدء تشغيل التطبيق من App.xaml.cs.
        /// تنفذ الخطوات التالية بالترتيب:
        /// 1. تبحث عن أي BundledTheme موجود في XAML (من App.xaml) وتُزيله إن وُجد.
        /// 2. تُدرج BundledTheme جديد برمجياً في الفهرس 0 مع السمة المطلوبة
        ///    والألوان الأساسية (Blue, Cyan).
        /// 3. تستبدل قاموس الألوان المخصص (Colors.Light.xaml / Colors.Dark.xaml)
        ///    حسب السمة الأولية (افتراضياً Light).
        /// 4. تحدّث سمة MaterialDesign الأساسية عبر PaletteHelper.
        /// 5. تطبّق مقياس الخط الافتراضي (1.0 = 100%).
        /// </summary>
        public static void Initialize(ThemeMode initialMode = ThemeMode.Light)
        {
            var app = Application.Current;
            if (app == null) return;

            LoadBundledTheme(initialMode);

            ApplyTheme(initialMode);

            ApplyFontScale(1.0);
        }

        /// <summary>
        /// يطبّق السمة المطلوبة (فاتحة أو داكنة) على التطبيق.
        /// آلية العمل:
        /// 1. يحدّد _currentTheme بالقيمة الجديدة.
        /// 2. يحدد مسار ملف الألوان المخصص (Colors.Light.xaml للفاتحة، Colors.Dark.xaml للداكنة).
        /// 3. يبحث عن قاموس الألوان القديم في MergedDictionaries (الذي يحتوي على Colors.Light أو Colors.Dark)
        ///    ويُزيله لاستبداله بالجديد.
        /// 4. يُنشئ ResourceDictionary جديد للمسار المحدد ويُدرجه في المكان المناسب
        ///    (بعد MaterialDesign3.Defaults مباشرة) لضمان ترتيب صحيح للموارد.
        /// 5. يستدعي UpdateMaterialDesignTheme لتحديث سمة MaterialDesign الأساسية (BaseTheme).
        /// 6. يُطلق حدث ThemeChanged لإعلام المشتركين.
        /// </summary>
        public static void ApplyTheme(ThemeMode mode)
        {
            var app = Application.Current;
            if (app == null) return;

            _currentTheme = mode;
            string uri = mode == ThemeMode.Light ? LightColorsUri : DarkColorsUri;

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

            var newColors = new ResourceDictionary { Source = new Uri(uri, UriKind.Relative) };
            int insertIdx = 2;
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

        /// <summary>
        /// يُبدّل بين السمة الفاتحة (Light) والداكنة (Dark) ببساطة.
        /// يقرأ السمة الحالية:
        /// - إذا كانت فاتحة، يطبّق الداكنة.
        /// - إذا كانت داكنة، يطبّق الفاتحة.
        /// هذه دالة اختصار (Convenience Method) تستدعي ApplyTheme داخلياً.
        /// تُستدعى من MainWindow عند النقر على زر تبديل السمة.
        /// </summary>
        public static void ToggleTheme()
        {
            ApplyTheme(_currentTheme == ThemeMode.Light ? ThemeMode.Dark : ThemeMode.Light);
        }

        /// <summary>
        /// تحديث سمة MaterialDesign الأساسية باستخدام PaletteHelper.
        /// تقوم بالخطوات التالية:
        /// 1. تُنشئ كائن PaletteHelper جديد.
        /// 2. تحصل على السمة الحالية من MaterialDesign عبر GetTheme().
        /// 3. تعيّن القاعدة (BaseTheme) إلى Light أو Dark حسب السمة المطلوبة.
        /// 4. تطبّع السمة الجديدة عبر SetTheme.
        /// إذا حدث أي استثناء أثناء هذه العملية (مثلاً لأن السمة لم تُحمّل بعد)،
        /// يتم تسجيل الخطأ في نافذة تصحيح الأخطاء (Debug.WriteLine) دون إيقاف التطبيق.
        /// </summary>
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

        /// <summary>
        /// يطبّق مقياس خط جديد (Font Scale) على جميع موارد أحجام الخطوط في التطبيق.
        /// آلية العمل:
        /// 1. يحدّ القيمة بين 0.5 و 2.0 باستخدام Math.Clamp.
        /// 2. يخزّن القيمة الجديدة في _currentFontScale.
        /// 3. يحدّث مورد (Resource) "FontScale" في Application.Current.Resources
        ///    ليتمكن XAML من استخدامه (مثل: {StaticResource FontScale}).
        /// 4. يمر على جميع الأحجام الأساسية في قاموس FontBaseSizes
        ///    (من FontSizeTiny = 9 إلى FontSizeDisplay = 36)
        ///    ويضرب كل قيمة في مقياس الخط الجديد مع تقريبها لمنزلة عشرية واحدة.
        /// 5. يُطلق حدث FontScaleChanged لإعلام المشتركين (مثل الصفحات المخصصة).
        /// مثال: ApplyFontScale(1.5) يضاعف جميع أحجام الخطوط بنسبة 50%.
        /// </summary>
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

        /// <summary>
        /// دالة مساعدة خاصة — تحذف أي BundledTheme موجود مسبقاً في MergedDictionaries
        /// (من App.xaml أو أي مصدر XAML آخر) وتُدرج نسخة برمجية جديدة في الفهرس 0.
        /// سبب ذلك: أحياناً يتم تعريف BundledTheme في XAML (App.xaml) ونحتاج لاستبداله
        /// برمجياً للتحكم الكامل بالسمة. بفعل ذلك:
        /// 1. نبحث عن أي ResourceDictionary مصدره يحتوي على "BundledTheme".
        /// 2. إذا وجدناه، نُزيله من MergedDictionaries.
        /// 3. نُنشئ BundledTheme جديد مع BaseTheme المناسب (فاتح/داكن)
        ///    والألوان الأساسية (Blue, Cyan) ونُدرجه في الفهرس 0.
        /// هذا يضمن أن السمة البرمجية هي المسيطرة على مظهر التطبيق.
        /// </summary>
        private static void LoadBundledTheme(ThemeMode mode)
        {
            var app = Application.Current;
            if (app == null) return;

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
