using System.Windows;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace Ui.Controls;

/// <summary>
/// عنصر تحكم مخصص (UserControl) لعرض بطاقة إحصائية في لوحة التحكم (Dashboard).
/// تعرض البطاقة ثلاثة عناصر رئيسية:
/// - أيقونة (Icon): من مكتبة MaterialDesign (مثل Package، AccountGroup، Cart).
/// - قيمة رقمية (Value): نص يمثل الإحصائية (مثل "150" أو "45,000 ر.س").
/// - تسمية توضيحية (Label): نص يصف الإحصائية (مثل "عدد المنتجات" أو "إجمالي المبيعات").
/// كما تدعم تخصيص لون خلفية الأيقونة (IconBackground) ولون الأيقونة نفسها (IconForeground)
/// عبر خصائص الإعتماد (Dependency Properties)، مما يسمح بتحديد ألوان مختلفة
/// لكل بطاقة في XAML بسهولة.
/// مثال: &lt;controls:StatCard IconKind="Package" Value="150" Label="منتج" IconBackground="Blue" /&gt;
/// </summary>
public partial class StatCard
{
    /// <summary>
    /// أيقونة البطاقة — تحدد شكل الرمز (Icon) الذي يظهر في أعلى البطاقة.
    /// القيمة من نوع PackIconKind من مكتبة MaterialDesign، وتدعم مئات الرموز.
    /// القيمة الافتراضية: PackIconKind.Package (صندوق).
    /// أمثلة على القيم المناسبة: ViewDashboard (لوحة)، AccountGroup (عملاء)، Cart (مبيعات).
    /// </summary>
    public PackIconKind IconKind
    {
        get => (PackIconKind)GetValue(IconKindProperty);
        set => SetValue(IconKindProperty, value);
    }

    /// <summary>
    /// القيمة الرقمية النصية المعروضة في وسط البطاقة — تمثل الإحصائية المراد عرضها.
    /// يمكن أن تكون عدداً (مثل "150") أو مبلغاً (مثل "45,000 ر.س") أو نسبة (مثل "85%").
    /// القيمة الافتراضية: "0".
    /// يتم تمريرها كـ string لإتاحة تنسيق مرن (إضافة عملة، فواصل آلاف، إلخ).
    /// </summary>
    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// التسمية التوضيحية (Label) التي تظهر أسفل القيمة — تصف ما تمثله الإحصائية.
    /// أمثلة: "عدد المنتجات"، "إجمالي المبيعات"، "العملاء النشطين".
    /// القيمة الافتراضية: string فارغة ("").
    /// </summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>
    /// لون خلفية الأيقونة — يُستخدم كلون للدائرة أو الشكل الخلفي للأيقونة.
    /// القيمة من نوع Brush (SolidColorBrush، LinearGradientBrush، إلخ).
    /// القيمة الافتراضية: null (بدون لون خلفية محدد — يُستخدم لون السمة الافتراضي).
    /// مثال: IconBackground="#2196F3" (أزرق) أو IconBackground="LightGreen".
    /// </summary>
    public Brush IconBackground
    {
        get => (Brush)GetValue(IconBackgroundProperty);
        set => SetValue(IconBackgroundProperty, value);
    }

    /// <summary>
    /// لون الأيقونة نفسها (لون رمز MaterialDesign المعروض).
    /// يتحكم في لون الرمز (مثل لون رمز Package أو AccountGroup).
    /// القيمة الافتراضية: null (بدون لون محدد — يُستخدم لون السمة الافتراضي).
    /// مثال: IconForeground="White" (أبيض) أو IconForeground="DarkBlue".
    /// </summary>
    public Brush IconForeground
    {
        get => (Brush)GetValue(IconForegroundProperty);
        set => SetValue(IconForegroundProperty, value);
    }

    /// <summary>
    /// خاصية الإعتماد (Dependency Property) للأيقونة (IconKind).
    /// تسمح لـ XAML بربط وتعيين قيمة IconKind مع دعم الـ Data Binding
    /// والـ Animation. القيمة الافتراضية: PackIconKind.Package.
    /// مثال XAML: IconKind="AccountGroup"
    /// </summary>
    public static readonly DependencyProperty IconKindProperty =
        DependencyProperty.Register(nameof(IconKind), typeof(PackIconKind), typeof(StatCard),
            new PropertyMetadata(PackIconKind.Package));

    /// <summary>
    /// خاصية الإعتماد (Dependency Property) للقيمة النصية (Value).
    /// تسمح لـ XAML بربط قيمة النص المعروض في البطاقة مع دعم الـ Data Binding.
    /// القيمة الافتراضية: "0".
    /// مثال XAML: Value="{Binding TotalProducts}"
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(StatCard),
            new PropertyMetadata("0"));

    /// <summary>
    /// خاصية الإعتماد (Dependency Property) للتسمية التوضيحية (Label).
    /// تسمح لـ XAML بربط النص الوصفي أسفل القيمة مع دعم الـ Data Binding.
    /// القيمة الافتراضية: "" (سلسلة فارغة).
    /// مثال XAML: Label="عدد المنتجات النشطة"
    /// </summary>
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(StatCard),
            new PropertyMetadata(""));

    /// <summary>
    /// خاصية الإعتماد (Dependency Property) للون خلفية الأيقونة (IconBackground).
    /// تسمح لـ XAML بربط وتعيين لون خلفية الأيقونة مع دعم الـ Data Binding.
    /// القيمة الافتراضية: null (بدون لون — يُستخدم لون السمة).
    /// مثال XAML: IconBackground="{StaticResource PrimaryBrush}"
    /// </summary>
    public static readonly DependencyProperty IconBackgroundProperty =
        DependencyProperty.Register(nameof(IconBackground), typeof(Brush), typeof(StatCard),
            new PropertyMetadata(null));

    /// <summary>
    /// خاصية الإعتماد (Dependency Property) للون الأيقونة نفسها (IconForeground).
    /// تسمح لـ XAML بربط وتعيين لون رمز MaterialDesign مع دعم الـ Data Binding.
    /// القيمة الافتراضية: null (بدون لون — يُستخدم لون السمة).
    /// مثال XAML: IconForeground="White"
    /// </summary>
    public static readonly DependencyProperty IconForegroundProperty =
        DependencyProperty.Register(nameof(IconForeground), typeof(Brush), typeof(StatCard),
            new PropertyMetadata(null));

    /// <summary>
    /// المُنشئ الافتراضي لـ StatCard.
    /// يستدعي InitializeComponent() لتحميل تعريف XAML الخاص بالعنصر
    /// (StatCard.xaml) الذي يحدد التركيب البصري للبطاقة (الأيقونة، القيمة، التسمية).
    /// يتم استدعاء هذا المُنشئ تلقائياً عند استخدام StatCard في XAML
    /// مثل: &lt;controls:StatCard IconKind="Package" Value="150" Label="منتج" /&gt;
    /// </summary>
    public StatCard()
    {
        InitializeComponent();
    }
}
