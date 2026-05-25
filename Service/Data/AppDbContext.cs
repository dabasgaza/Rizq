using System.Reflection;
using Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Service.Data;

/// <summary>
/// يمثل فئة سياق قاعدة البيانات (Database Context) المسؤولة عن التفاعل مع قاعدة البيانات
/// باستخدام تقنية Entity Framework Core. تحتوي هذه الفئة على جميع جداول قاعدة البيانات
/// المعرّفة كخصائص من نوع DbSet، مثل المنتجات والعملاء والفواتير.
/// عند تنفيذ أي استعلام أو حفظ تغييرات، يتم ذلك عبر كائن من هذه الفئة.
/// تقوم بتطبيق إعدادات الكيانات (Entity Configurations) تلقائياً من مكتبة Domain
/// عند بناء النموذج (OnModelCreating)، وتستخدم المعترضات (Interceptors)
/// المسجلة في App.xaml.cs لمراقبة الأداء والتقاط الأخطاء.
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// المُنشئ — يستقبل خيارات اتصال قاعدة البيانات (DbContextOptions) من حاوية DI
    /// ويمررها إلى الفئة الأساسية DbContext.
    /// هذه الخيارات تحدد موفر قاعدة البيانات (SQL Server)، سلسلة الاتصال،
    /// والمعترضات مثل ExceptionInterceptor و QueryPerformanceInterceptor.
    /// يتم إنشاء هذا السياق تلقائياً عند الطلب من الخدمات أو من IDbContextFactory.
    /// </summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // --- جداول قاعدة البيانات (DbSets) ---

    /// <summary> جدول فئات المنتجات — يحفظ جميع التصنيفات مثل "معلبات"، "مشروبات"، "منظفات"، إلخ. يستخدم لتنظيم المنتجات وتسهيل البحث والتصفية حسب الفئة. </summary>
    public DbSet<Category> Categories => Set<Category>();
    
    /// <summary> جدول وحدات القياس — يخزن وحدات القياس المستخدمة للمنتجات مثل "حبة"، "كيلو"، "كرتون"، "لتر". يستخدم لتوحيد طريقة قياس الكميات في عمليات البيع والشراء والمخزون. </summary>
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    
    /// <summary> جدول المنتجات — السجل الرئيسي لجميع المنتجات في النظام. يحتوي على اسم المنتج، رمز الباركود، السعر، وحدة القياس، الفئة، والحد الأدنى للمخزون. كل عملية بيع أو شراء ترتبط بمنتج معين من هذا الجدول. </summary>
    public DbSet<Product> Products => Set<Product>();
    
    /// <summary> جدول دفعات المنتجات — يخزن دفعات المنتجات الواردة من الموردين. كل دفعة لها تاريخ صلاحية، تكلفة شراء، وكمية محددة. يستخدم لتتبع المخزون بتفصيل أكبر (FIFO) وحساب التكلفة بدقة عند البيع. </summary>
    public DbSet<ProductBatch> ProductBatches => Set<ProductBatch>();
    
    /// <summary> جدول الموردين — يخزن بيانات الموردين (شركات التوريد) مثل الاسم، رقم الهاتف، العنوان، ورصيد الذمة المالية. يستخدم في أوامر الشراء وتسديد المدفوعات وتتبع الديون المستحقة للموردين. </summary>
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    
    /// <summary> جدول العملاء — يخزن بيانات العملاء مثل الاسم، رقم الهاتف، العنوان، ورصيد الديون. يُستخدم في فواتير البيع وتسديدات الديون وتتبع المبالغ المستحقة على العملاء. </summary>
    public DbSet<Customer> Customers => Set<Customer>();
    
    /// <summary> جدول فواتير البيع — يسجل كل عملية بيع (فاتورة) برقم فاتورة فريد، تاريخ، العميل، إجمالي المبلغ، الخصم، والمبلغ المدفوع. يمثل رأس الفاتورة الذي يرتبط بجدول SaleItems الذي يحتوي على تفاصيل الأصناف المباعة. </summary>
    public DbSet<Sale> Sales => Set<Sale>();
    
    /// <summary> جدول تفاصيل فواتير البيع — يحتوي على بنود كل فاتورة: المنتج، الكمية، السعر، الخصم على البند، والإجمالي. يرتبط بجدول Sales عبر مفتاح أجنبي (SaleId). يستخدم لحساب الإيرادات وإدارة المخزون بدقة. </summary>
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    
    /// <summary> جدول أوامر الشراء — يسجل طلبات الشراء المقدمة إلى الموردين. يحتوي على تاريخ الطلب، المورد، المبلغ الإجمالي، وحالة الدفع. يرتبط بجدول PurchaseOrderItems الذي يحدد المنتجات والكميات المشتراة في كل أمر. </summary>
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    
    /// <summary> جدول تفاصيل أوامر الشراء — يحتوي على بنود كل أمر شراء: المنتج، الكمية المشتراة، سعر الشراء، والإجمالي. يرتبط بجدول PurchaseOrders عبر مفتاح أجنبي. يستخدم لتحديث المخزون وحساب التكاليف عند استلام البضاعة. </summary>
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    
    /// <summary> جدول المدفوعات — يسجل جميع المدفوعات النقدية وغير النقدية المرتبطة بفواتير البيع وأوامر الشراء. يحتوي على المبلغ، تاريخ الدفع، طريقة الدفع، ونوع العملية (بيع/شراء). يستخدم لتتبع التدفقات المالية اليومية. </summary>
    public DbSet<Payment> Payments => Set<Payment>();
    
    /// <summary> جدول المصروفات التشغيلية — يسجل جميع المصروفات اليومية للمتجر أو الشركة مثل الإيجار، فواتير الكهرباء، الرواتب، الصيانة، والنقل. يحتوي على المبلغ، التاريخ، البيان، والفئة. يساعد في تحليل التكاليف التشغيلية وإدارة الربحية. </summary>
    public DbSet<Expense> Expenses => Set<Expense>();
    
    /// <summary> جدول تسديدات ديون العملاء — يسجل المبالغ التي يدفعها العملاء لتسديد ديونهم السابقة. يحتوي على المبلغ المدفوع، تاريخ التسديد، ورقم الفاتورة أو العملية المرتبطة. يستخدم لتحديث رصيد العميل المالي وعرض سجل المدفوعات. </summary>
    public DbSet<CustomerDebtPayment> CustomerDebtPayments => Set<CustomerDebtPayment>();
    
    /// <summary> جدول تسديدات ديون الموردين — يسجل المبالغ التي تدفعها الشركة للموردين لتسوية الذمم المالية المستحقة. يحتوي على المبلغ، تاريخ الدفع، ورقم أمر الشراء المرتبط. يساعد في تتبع المبالغ المتبقية وإدارة العلاقات المالية مع الموردين. </summary>
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();
    
    /// <summary> جدول مستخدمي النظام — يخزن بيانات المستخدمين المسموح لهم بتسجيل الدخول إلى النظام مثل اسم المستخدم، كلمة المرور (مشفرة)، الصلاحيات، وآخر تسجيل دخول. يُستخدم في شاشة تسجيل الدخول وإدارة صلاحيات الوصول إلى أجزاء النظام المختلفة. </summary>
    public DbSet<User> Users => Set<User>();
    
    /// <summary> جدول طرق الدفع — يخزن طرق الدفع المتاحة مثل "نقدي"، "بطاقة ائتمان"، "مدى"، "تحويل بنكي"، "آجل". يستخدم في فواتير البيع وأوامر الشراء لتحديد كيفية سداد المبلغ. يمكن إضافة طرق دفع جديدة من شاشة الإعدادات. </summary>
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    /// <summary>
    /// يتم استدعاء هذه الدالة تلقائياً عند بناء نموذج قاعدة البيانات (Model) لأول مرة.
    /// تقوم بتطبيق جميع إعدادات الكيانات (IEntityTypeConfiguration) الموجودة في مكتبة Domain
    /// باستخدام ApplyConfigurationsFromAssembly، وذلك بالبحث في نفس التجميعة (Assembly)
    /// التي تحتوي على فئة Category.
    /// هذه الإعدادات تحدد قواعد مثل: طول الحقول، الفهارس (Indexes)، القيود (Constraints)،
    /// والعلاقات بين الجداول (Relationships). يتم تطبيقها مرة واحدة فقط عند بدء التشغيل
    /// وتساعد في ضمان تناسق بنية قاعدة البيانات مع تعريفات الكيانات.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // تطبيق جميع الإعدادات (Configurations) الموجودة في نفس مكتبة (Assembly) فئة Category (مكتبة Domain)
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetAssembly(typeof(Category))!);
    }
}
