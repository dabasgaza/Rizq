using Microsoft.EntityFrameworkCore;

namespace Service.Data;

/// <summary>
/// واجهة مصنع سياق قاعدة البيانات (Factory Pattern) لإنشاء كائنات AppDbContext.
/// تستخدم لفصل عملية إنشاء السياق عن استخدامه، مما يسهل اختبار الوحدة (Unit Testing)
/// وإدارة دورة حياة السياق في التطبيقات التي تحتاج إلى إنشاء سياقات متعددة.
/// بدلاً من استخدام new AppDbContext() مباشرة في كل مكان، نستخدم هذه الواجهة
/// ليتم حقنها عبر Dependency Injection. هذا يسمح لنا بتغيير طريقة إنشاء السياق
/// دون تعديل الكود المستهلك، كما يسهل إنشاء سياقات مستقلة للعمليات المتزامنة.
/// مثال على الاستخدام: IDbContextFactory factory; var db = factory.Create();
/// </summary>
public interface IDbContextFactory
{
    /// <summary>
    /// تُنشئ وتُرجِع كيان AppDbContext جديد وجاهز للاستخدام.
    /// في كل مرة تُستدعى فيها هذه الدالة، يتم إنشاء سياق جديد بمفرده
    /// (ليس له علاقة بالسياقات السابقة). هذا مفيد للعمليات المستقلة
    /// مثل تشغيل الترحيلات (Migrations) أو تنفيذ استعلامات في الخلفية.
    /// المتطلبات: يجب تهيئة المصنع بخيارات الاتصال (DbContextOptions) قبل الاستدعاء.
    /// </summary>
    AppDbContext Create();
}

/// <summary>
/// تطبيق عملي (Implementation) لواجهة IDbContextFactory لإنشاء كائنات AppDbContext.
/// يستقبل DbContextOptions&lt;AppDbContext&gt; عن طريق حقن التبعيات (Dependency Injection)
/// ويحتفظ بها في حقل خاص (_options). عند استدعاء Create()، يُنشئ سياق AppDbContext جديد
/// باستخدام هذه الخيارات المخزنة. هذا التطبيق يضمن أن جميع السياقات المُنشأة تستخدم
/// نفس إعدادات الاتصال (مثل سلسلة الاتصال، والمعترضات، والموفر).
/// </summary>
public class DbContextFactory : IDbContextFactory
{
    private readonly DbContextOptions<AppDbContext> _options;

    /// <summary>
    /// المُنشئ — يستقبل خيارات سياق قاعدة البيانات (DbContextOptions) من حاوية DI
    /// ويحتفظ بها في الحقل الخاص _options.
    /// هذه الخيارات تحدد موفر قاعدة البيانات (SQL Server)، سلسلة الاتصال،
    /// والمعترضات (Interceptors) التي تم تسجيلها في App.xaml.cs.
    /// يتم استدعاء هذا المُنشئ تلقائياً عند طلب IDbContextFactory من حاوية DI.
    /// </summary>
    public DbContextFactory(DbContextOptions<AppDbContext> options)
    {
        _options = options;
    }

    /// <summary>
    /// يُنشئ ويُرجِع كيان AppDbContext جديد باستخدام الخيارات المخزنة (DbContextOptions).
    /// في كل استدعاء، يتم إنشاء كائن AppDbContext مستقل بمفرده،
    /// مما يسمح باستخدامات متعددة ومستقلة في نفس الوقت (مثلاً في خيوط معالجة مختلفة).
    /// لا يحتاج المتصل إلى تمرير أي معاملات، فكل الإعدادات محفوظة مسبقاً.
    /// مثال: using var db = factory.Create(); var products = db.Products.ToList();
    /// </summary>
    public AppDbContext Create()
    {
        return new AppDbContext(_options);
    }
}
