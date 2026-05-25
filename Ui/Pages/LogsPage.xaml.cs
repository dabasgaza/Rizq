using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ui.Pages;

/// <summary>
/// صفحة عرض سجلات النظام (Logs) — هذه الصفحة مخصصة لعرض وتحليل ملفات السجلات التي يسجلها النظام
/// أثناء التشغيل. تعتبر أداة تشخيص مهمة للمطورين ومسؤولي النظام لفهم ما يحدث داخل التطبيق.
/// الميزات الرئيسية للصفحة:
/// - قراءة ملفات السجلات: تقوم بقراءة الملفات النصية من مجلد Logs الموجود بجانب ملفات البرنامج.
/// - اختيار ملف السجل: قائمة منسدلة تعرض جميع ملفات السجلات المتاحة (مرتبة من الأحدث للأقدم).
/// - عرض السجلات في جدول: كل سطر في ملف السجل يتحول إلى مدخلة منفصلة في الجدول
///   (الأحدث أولاً) مع الطابع الزمني، مستوى الخطورة، والرسالة.
/// - التصفية حسب مستوى الخطورة: يمكن إظهار سجلات مستوى معين فقط
///   (INF = معلومات، WRN = تحذير، ERR = خطأ، FTL = خطأ قاتل).
/// - البحث النصي: البحث في نص الرسالة أو نص الاستثناء.
/// - لوحة التفاصيل: عند اختيار مدخلة من الجدول، يتم عرض تفاصيلها كاملة في لوحة جانبية
///   مع تلوين الشارة حسب مستوى الخطورة (أزرق للمعلومات، برتقالي للتحذيرات، أحمر للأخطاء،
///   بنفسجي للأخطاء القاتلة).
/// - إعادة التحميل: زر لتحديث محتوى السجل أو قائمة الملفات.
/// هذه الصفحة لا تحتاج إلى خدمات خارجية — تقرأ الملفات مباشرة من نظام الملفات.
/// </summary>
public partial class LogsPage : UserControl
{
    /// <summary>
    /// كيان (Model) يمثل مدخلة واحدة في سجل النظام — يستخدم لتحويل النص الخام
    /// من ملف السجل إلى كائن منظم يمكن عرضه في الجدول.
    /// الحقول المتوفرة:
    /// - Timestamp: تاريخ ووقت حدوث السجل بدقة (yyyy-MM-dd HH:mm:ss.fff zzz).
    /// - Level: مستوى الخطورة — أحد القيم: INF (معلومات)، WRN (تحذير)، ERR (خطأ)، FTL (خطأ قاتل).
    /// - Message: نص الرسالة المسجلة (تصف ما حدث).
    /// - Exception: تفاصيل الاستثناء (الخطأ البرمجي) إن وجد — يمكن أن يكون نصاً طويلاً من عدة أسطر.
    /// يستخدم في جميع عمليات عرض وتصفية السجلات في الصفحة.
    /// </summary>
    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string Level { get; set; } = "INF";
        public string Message { get; set; } = string.Empty;
        public string Exception { get; set; } = string.Empty;
    }

    private List<LogEntry> _allEntries = new();

    /// <summary>
    /// المُنشئ (Constructor) - يتم استدعاؤه تلقائياً عند فتح صفحة السجلات.
    /// لا يحتاج إلى خدمات خارجية — يعتمد فقط على قراءة ملفات النظام.
    /// يقوم بتسجيل معالج لحدث IsVisibleChanged بحيث يتم تحميل قائمة ملفات السجلات
    /// المتاحة كلما أصبحت الصفحة مرئية للمستخدم. هذا يضمن أن القائمة محدثة دائماً
    /// (مثلاً إذا تم إنشاء ملف سجل جديد أثناء تشغيل البرنامج).
    /// </summary>
    public LogsPage()
    {
        InitializeComponent();
        IsVisibleChanged += (s, e) =>
        {
            if ((bool)e.NewValue)
            {
                LoadLogFiles();
            }
        };
    }

    /// <summary>
    /// تحميل قائمة ملفات السجلات من مجلد Logs وعرضها في القائمة المنسدلة.
    /// متى يتم استدعاؤه: عند ظهور الصفحة لأول مرة أو عند الضغط على زر التحديث.
    /// ماذا يفعل بالتفصيل:
    /// 1. يحدد مسار مجلد Logs (بجانب ملفات البرنامج الرئيسية).
    /// 2. آلية التحقق: إذا كان المجلد غير موجود، يتم إنشاؤه تلقائياً
    ///    (حتى لا يتسبب بخطأ إذا كان هذا أول تشغيل للبرنامج).
    /// 3. يبحث عن جميع الملفات التي تبدأ بـ "log-" ولها امتداد ".txt"
    ///    (نمط: log-*.txt).
    /// 4. يرتب الملفات تنازلياً (من الأحدث للأقدم) ويعرضها في القائمة المنسدلة (LogFileFilter).
    /// 5. عند العثور على ملفات، يختار الملف الأحدث تلقائياً (SelectedIndex = 0)
    ///    ليبدأ تحميل محتواه فوراً.
    /// 6. إذا لم يتم العثور على أي ملفات، يتم تفريغ الجدول (ItemsSource = null).
    /// آلية التعامل مع الأخطاء: أي خطأ في قراءة المجلد يتم التقاطه وعرضه في صندوق رسالة
    /// لحماية الصفحة من التوقف المفاجئ.
    /// </summary>
    private void LoadLogFiles()
    {
        try
        {
            var logsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(logsDir))
            {
                Directory.CreateDirectory(logsDir);
            }

            var files = Directory.GetFiles(logsDir, "log-*.txt")
                                 .Select(Path.GetFileName)
                                 .Where(f => f != null)
                                 .OrderByDescending(f => f)
                                 .ToList();

            LogFileFilter.ItemsSource = files;
            if (files.Count > 0)
            {
                LogFileFilter.SelectedIndex = 0;
            }
            else
            {
                LogsGrid.ItemsSource = null;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"خطأ أثناء قراءة قائمة ملفات السجلات: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// تحميل وتحليل محتوى ملف سجل محدد.
    /// متى يتم استدعاؤه: عند اختيار ملف من القائمة المنسدلة (LogFileFilter).
    /// ماذا يفعل بالتفصيل:
    /// 1. يبني المسار الكامل للملف باستخدام مجلد Logs واسم الملف المحدد.
    /// 2. يستدعي الدالة ParseLogFile التي تقوم بقراءة الملف وتحويل كل سطر
    ///    إلى كائن LogEntry.
    /// 3. بعد التحليل، يقوم بتخزين النتائج في _allEntries ثم يستدعي ApplyFilters()
    ///    لتطبيق فلاتر مستوى السجل والبحث النصي (إذا كانت هناك فلاتر نشطة).
    /// آلية التعامل مع الأخطاء: إذا حدث أي خطأ أثناء قراءة الملف (مثل ملف محذوف أو تالف)،
    /// يتم عرض رسالة خطأ في صندوق رسالة والصفحة تستمر في العمل بشكل طبيعي.
    /// </summary>
    private void LoadLogsFromFile(string fileName)
    {
        try
        {
            var logsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            var filePath = Path.Combine(logsDir, fileName);

            _allEntries = ParseLogFile(filePath);
            ApplyFilters();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"خطأ أثناء قراءة ملف السجل: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// تحليل ملف السجل النصي وتحويله إلى قائمة من كائنات LogEntry.
    /// متى يتم استدعاؤه: من دالة LoadLogsFromFile بعد اختيار ملف سجل.
    /// ماذا يفعل بالتفصيل:
    /// 1. يفتح الملف للقراءة مع مشاركة القراءة (FileShare.ReadWrite) — هذا يسمح
    ///    للبرامج الأخرى بمواصلة الكتابة في الملف أثناء قراءتنا له.
    /// 2. يقرأ الملف سطراً سطراً ويحاول تحليل كل سطر باستخدام دالة TryParseLine.
    /// 3. آلية التحليل:
    ///    - إذا نجح تحليل السطر (TryParseLine تعيد true):
    ///      * يتم حفظ المدخلة السابقة (إن وجدت) في القائمة.
    ///      * يتم إنشاء مدخلة جديدة من هذا السطر.
    ///    - إذا فشل تحليل السطر (مثلاً سطر استمرار لاستثناء):
    ///      * يتم إضافة السطر الحالي إلى حقل Exception للمدخلة الحالية.
    ///      * إذا كانت المدخلة الحالية ليس لديها Exception بعد، يتم وضع السطر كأول سطر استثناء.
    ///      * إذا كان لديها Exception بالفعل، يتم إضافة السطر الجديد في سطر جديد.
    /// 4. بعد الانتهاء من قراءة جميع الأسطر، يتم عكس ترتيب القائمة (Reverse)
    ///    بحيث تظهر أحدث المدخلات في أعلى الجدول.
    /// التعامل مع الأخطاء: إذا كان الملف غير موجود، تعيد قائمة فارغة بدون خطأ.
    /// </summary>
    private List<LogEntry> ParseLogFile(string filePath)
    {
        var entries = new List<LogEntry>();
        if (!File.Exists(filePath)) return entries;

        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(fs);

        LogEntry? currentEntry = null;
        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            if (TryParseLine(line, out var timestamp, out var level, out var message))
            {
                if (currentEntry != null)
                {
                    entries.Add(currentEntry);
                }

                currentEntry = new LogEntry
                {
                    Timestamp = timestamp,
                    Level = level,
                    Message = message
                };
            }
            else
            {
                if (currentEntry != null)
                {
                    if (string.IsNullOrEmpty(currentEntry.Exception))
                        currentEntry.Exception = line;
                    else
                        currentEntry.Exception += Environment.NewLine + line;
                }
            }
        }

        if (currentEntry != null)
        {
            entries.Add(currentEntry);
        }

        entries.Reverse();
        return entries;
    }

    /// <summary>
    /// محاولة تحليل سطر نصي من ملف السجل إلى مكوناته الأساسية.
    /// متى يتم استدعاؤه: لكل سطر في ملف السجل أثناء عملية التحليل في ParseLogFile.
    /// ماذا يفعل بالتفصيل:
    /// 1. التنسيق المتوقع للسطر: "yyyy-MM-dd HH:mm:ss [LEVEL] message"
    ///    مثال: "2025-01-15 10:30:45 [INF] تم بدء تشغيل التطبيق"
    /// 2. آلية التحقق (Validation):
    ///    - يتأكد أولاً أن السطر ليس فارغاً وطوله لا يقل عن 30 حرفاً
    ///      (أقصر من ذلك لا يمكن أن يكون سجل صحيح).
    ///    - يبحث عن قوس [ لبداية مستوى الخطورة وقوس ] لنهايته.
    ///    - يجب أن يكون مكان القوس [ بعد 20 حرفاً على الأقل (لإفساح مجال للتاريخ).
    ///    - يجب أن تكون المسافة بين القوسين حرفاً واحداً على الأقل.
    /// 3. إذا تحققت الشروط:
    ///    - يستخرج جزء التاريخ (كل ما قبل القوس [).
    ///    - يحاول تحويله إلى DateTime باستخدام TryParse.
    ///    - إذا نجح تحويل التاريخ: يستخرج مستوى الخطورة (بين القوسين) والرسالة (بعد القوس ]).
    ///    - يعيد true للإشارة إلى نجاح التحليل.
    /// 4. إذا لم يتحقق أي شرط، يعيد false ومدخلات الخرج تكون بقيمها الافتراضية
    ///    (timestamp = default, level = "INF", message = "").
    /// </summary>
    private bool TryParseLine(string line, out DateTime timestamp, out string level, out string message)
    {
        timestamp = default;
        level = "INF";
        message = string.Empty;

        if (string.IsNullOrWhiteSpace(line) || line.Length < 30) return false;

        int levelStart = line.IndexOf('[');
        int levelEnd = line.IndexOf(']');

        if (levelStart > 20 && levelEnd > levelStart + 1)
        {
            string tsPart = line.Substring(0, levelStart).Trim();
            if (DateTime.TryParse(tsPart, out timestamp))
            {
                level = line.Substring(levelStart + 1, levelEnd - levelStart - 1).Trim();
                message = line.Substring(levelEnd + 1).Trim();
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// تطبيق فلاتر مستوى السجل والبحث النصي على قائمة المدخلات المحملة.
    /// متى يتم استدعاؤه: بعد تحميل ملف سجل جديد، أو عند تغيير فلتر المستوى،
    /// أو عند تغيير نص البحث، أو عند الضغط على زر التحديث.
    /// ماذا يفعل بالتفصيل:
    /// 1. التحقق من وجود المكونات المرئية (SearchBox, LogLevelFilter, LogsGrid)
    ///    — إذا كانت null (لم يتم تهيئتها بعد)، يتوقف فوراً بدون خطأ.
    /// 2. يبدأ من جميع المدخلات (_allEntries) ويطبق عليها:
    ///    أ. فلتر مستوى السجل (LogLevelFilter):
    ///       - يأخذ العنصر المحدد من القائمة المنسدلة.
    ///       - إذا كان Tag الخاص به لا يساوي "ALL" (أي تم اختيار مستوى معين)،
    ///         يتم تصفية المدخلات لإظهار فقط تلك التي تطابق المستوى المختار.
    ///    ب. فلتر البحث النصي (SearchBox):
    ///       - يأخذ النص من صندوق البحث.
    ///       - إذا لم يكن النص فارغاً، يتم تصفية المدخلات لإظهار فقط تلك التي
    ///         تحتوي رسالتها (Message) أو استثنائها (Exception) على نص البحث
    ///         مع تجاهل حالة الأحرف.
    /// 3. بعد تطبيق جميع الفلاتر، يتم تحديث مصدر بيانات الجدول (LogsGrid.ItemsSource)
    ///    بالنتيجة المفلترة.
    /// 4. يتم إخفاء لوحة التفاصيل (DetailPanel) لأن التحديد السابق قد لا يكون صحيحاً بعد التصفية.
    /// ملاحظة: التصفية تتم على الذاكرة (In-Memory) — لا يتم إعادة قراءة الملف من جديد.
    /// </summary>
    private void ApplyFilters()
    {
        if (SearchBox == null || LogLevelFilter == null || LogsGrid == null)
            return;

        var filtered = _allEntries.AsEnumerable();

        if (LogLevelFilter.SelectedItem is ComboBoxItem selectedLevelItem && selectedLevelItem.Tag is string levelTag && levelTag != "ALL")
        {
            filtered = filtered.Where(e => e.Level.Equals(levelTag, StringComparison.OrdinalIgnoreCase));
        }

        string search = SearchBox.Text?.Trim() ?? "";
        if (!string.IsNullOrEmpty(search))
        {
            filtered = filtered.Where(e => e.Message.Contains(search, StringComparison.OrdinalIgnoreCase) || 
                                           e.Exception.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        LogsGrid.ItemsSource = filtered.ToList();
        DetailPanel.Visibility = Visibility.Collapsed;
    }

    /// <summary>
    /// معالج حدث اختيار ملف من القائمة المنسدلة لملفات السجلات.
    /// متى يتم استدعاؤه: عندما يختار المستخدم ملف سجل مختلفاً من قائمة LogFileFilter.
    /// ماذا يفعل: يأخذ اسم الملف المحدد ويستدعي LoadLogsFromFile لتحميل محتواه وتحليله.
    /// </summary>
    private void LogFileFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LogFileFilter.SelectedItem is string selectedFile)
        {
            LoadLogsFromFile(selectedFile);
        }
    }

    /// <summary>
    /// معالج حدث تغيير فلتر مستوى السجل في القائمة المنسدلة.
    /// متى يتم استدعاؤه: عندما يختار المستخدم مستوى خطورة معيناً من قائمة LogLevelFilter
    /// (ALL = الكل، INF = معلومات، WRN = تحذير، ERR = خطأ، FTL = خطأ قاتل).
    /// ماذا يفعل: يستدعي ApplyFilters() لإعادة تطبيق الفلتر الجديد على القائمة المحملة —
    /// تظهر فقط المدخلات التي تطابق المستوى المختار.
    /// </summary>
    private void LogLevelFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilters();
    }

    /// <summary>
    /// معالج حدث تغيير النص في صندوق البحث.
    /// متى يتم استدعاؤه: مع كل حرف يكتبه أو يمسحه المستخدم في صندوق البحث.
    /// ماذا يفعل: يستدعي ApplyFilters() لإعادة تطبيق الفلتر النصي — تظهر فقط المدخلات
    /// التي تحتوي رسالتها أو استثنائها على النص المطلوب. يتيح البحث الفوري مع كل حرف.
    /// </summary>
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilters();
    }

    /// <summary>
    /// معالج حدث الضغط على زر "تحديث" (Refresh).
    /// متى يتم استدعاؤه: عند نقر المستخدم على زر التحديث في شريط الأدوات.
    /// ماذا يفعل: 
    /// - إذا كان هناك ملف سجل محدد حالياً، يقوم بإعادة تحميل محتواه (لتحديث أي أسطر جديدة
    ///   تمت إضافتها منذ آخر قراءة).
    /// - إذا لم يكن هناك ملف محدد، يقوم بإعادة تحميل قائمة الملفات (LogFileFilter)
    ///   للبحث عن أي ملفات جديدة تم إنشاؤها.
    /// هذا الزر مفيد جداً عند مراقبة السجلات المباشرة (live logs).
    /// </summary>
    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
    {
        if (LogFileFilter.SelectedItem is string selectedFile)
        {
            LoadLogsFromFile(selectedFile);
        }
        else
        {
            LoadLogFiles();
        }
    }

    /// <summary>
    /// معالج حدث تحديد مدخلة في جدول السجلات.
    /// متى يتم استدعاؤه: عندما ينقر المستخدم على صف معين في جدول السجلات.
    /// ماذا يفعل بالتفصيل:
    /// 1. يتحقق مما إذا كان هناك عنصر محدد (SelectedItem) من نوع LogEntry.
    /// 2. إذا كان هناك عنصر محدد:
    ///    - يظهر لوحة التفاصيل (DetailPanel.Visibility = Visible).
    ///    - يعرض الطابع الزمني بدقة (بما في ذلك أجزاء الثانية والميللي ثانية والمنطقة الزمنية).
    ///    - يعرض مستوى الخطورة في شارة ملونة.
    ///    - يعرض نص الرسالة.
    ///    - يستدعي StyleDetailBadge() لتلوين الشارة حسب المستوى.
    ///    - إذا كانت هناك تفاصيل استثناء (Exception):
    ///      * يظهر قسم الاستثناء.
    ///      * يعرض نص الاستثناء كاملاً (قد يكون طويلاً بعدة أسطر).
    ///    - إذا لم يكن هناك استثناء: يخفي قسم الاستثناء.
    /// 3. إذا لم يكن هناك عنصر محدد (مثلاً بعد إعادة التحميل): يخفي لوحة التفاصيل بالكامل.
    /// </summary>
    private void LogsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LogsGrid.SelectedItem is LogEntry entry)
        {
            DetailPanel.Visibility = Visibility.Visible;
            DetailTime.Text = entry.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff zzz");
            DetailLevelText.Text = entry.Level;
            DetailMessageText.Text = entry.Message;

            StyleDetailBadge(entry.Level);

            if (!string.IsNullOrEmpty(entry.Exception))
            {
                ExceptionSection.Visibility = Visibility.Visible;
                DetailExceptionText.Text = entry.Exception;
            }
            else
            {
                ExceptionSection.Visibility = Visibility.Collapsed;
                DetailExceptionText.Text = string.Empty;
            }
        }
        else
        {
            DetailPanel.Visibility = Visibility.Collapsed;
        }
    }

    /// <summary>
    /// تطبيق الألوان المناسبة على شارة مستوى السجل في لوحة التفاصيل.
    /// متى يتم استدعاؤه: من دالة LogsGrid_SelectionChanged عند اختيار مدخلة.
    /// ماذا يفعل: يقوم بتغيير لون خلفية الشارة (DetailLevelBadge) ولون نص المستوى
    /// (DetailLevelText) بناءً على مستوى الخطورة:
    /// - INF (معلومات): خلفية زرقاء فاتحة (#E3F2FD) مع نص أزرق غامق (#1565C0).
    /// - WRN (تحذير): خلفية برتقالية فاتحة (#FFF8E1) مع نص برتقالي غامق (#FF8F00).
    /// - ERR (خطأ): خلفية حمراء فاتحة (#FFEBEE) مع نص أحمر غامق (#C62828).
    /// - FTL (خطأ قاتل): خلفية بنفسجية فاتحة (#F3E5F5) مع نص بنفسجي غامق (#6A1B9A).
    /// - أي مستوى آخر: خلفية رمادي فاتح ونص أسود.
    /// هذا التلوين يساعد المستخدم على التعرف بسرعة على مستوى خطورة المشكلة
    /// بمجرد النظر إلى لون الشارة.
    /// </summary>
    private void StyleDetailBadge(string level)
    {
        switch (level)
        {
            case "INF":
                DetailLevelBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E3F2FD"));
                DetailLevelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1565C0"));
                break;
            case "WRN":
                DetailLevelBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF8E1"));
                DetailLevelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF8F00"));
                break;
            case "ERR":
                DetailLevelBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEBEE"));
                DetailLevelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828"));
                break;
            case "FTL":
                DetailLevelBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3E5F5"));
                DetailLevelText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6A1B9A"));
                break;
            default:
                DetailLevelBadge.Background = Brushes.LightGray;
                DetailLevelText.Foreground = Brushes.Black;
                break;
        }
    }
}
