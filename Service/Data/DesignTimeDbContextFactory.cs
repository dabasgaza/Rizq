using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace Service.Data;

/// <summary>
/// مصنع سياق قاعدة البيانات المستخدم في وقت التصميم (Design-Time) لأدوات EF Core
/// مثل إضافة الهجرات (Migrations) عبر الأمر Add-Migration وتحديث قاعدة البيانات.
/// هذه الفئة ضرورية لأن أدوات EF Core في وقت التصميم لا تستطيع الوصول إلى حاوية DI،
/// لذلك نحتاج إلى طريقة لإنشاء السياق يدوياً بقراءة سلسلة الاتصال من ملف الإعدادات.
/// يقوم بالبحث عن ملف appsettings.json في مجلد مشروع Ui أولاً،
/// وإذا لم يجده يستخدم سلسلة اتصال افتراضية للخادم المحلي (localhost).
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>
    /// تنشئ كيان AppDbContext جاهزاً للاستخدام من قبل أدوات EF Core في وقت التصميم.
    /// تتبع هذه الدالة الخطوات التالية:
    /// 1. تحاول تحديد مسار مجلد Ui (بالصعود من مجلد العمل الحالي).
    /// 2. تقرأ ملف appsettings.json من ذلك المجلد باستخدام ConfigurationBuilder.
    /// 3. تستخرج سلسلة الاتصال المسماة "DefaultConnection".
    /// 4. إذا فشلت أي خطوة أو كانت السلسلة فارغة، تستخدم سلسلة اتصال افتراضية:
    ///    "Server=localhost;Database=RizqDb;Trusted_Connection=True;TrustServerCertificate=True;".
    /// 5. تُنشئ DbContextOptionsBuilder مع موفر SQL Server والسلسلة.
    /// 6. تُرجِع AppDbContext جديد بالخيارات المُعدّة.
    /// </summary>
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        // محاولة قراءة سلسلة الاتصال من ملف Ui/appsettings.json
        string connectionString = "";
        try
        {
            var basePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "Ui");
            if (!Directory.Exists(basePath))
            {
                basePath = Directory.GetCurrentDirectory();
            }

            var configuration = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: true)
                .Build();

            connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }
        catch
        {
            // استخدام القيمة الافتراضية في حال فشل قراءة الملف
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Server=localhost;Database=RizqDb;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        optionsBuilder.UseSqlServer(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
