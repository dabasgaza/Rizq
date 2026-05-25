using System;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Service.Common;

/// <summary>
/// توفر دوال إضافية (Extension Methods) لتحويل الاستثناءات (Exceptions) إلى رسائل خطأ مفهومة باللغة العربية
/// باستخدام نمط النتيجة (Result Pattern)، مع تسجيل الاستثناء تلقائياً في سجل الأحداث (Logger).
/// تساعد هذه الدوال في تحسين تجربة المستخدم بعرض رسائل واضحة ومفهومة بدلاً من رسائل الاستثناءات التقنية المعقدة.
/// على سبيل المثال، بدلاً من ظهور رسالة "Violation of UNIQUE KEY constraint"، تظهر رسالة "الرمز الشريطي مستخدم بالفعل".
/// كما تقوم بتسجيل الاستثناء كاملاً في ملف السجلات (Log) ليتمكن المطور من تتبع المشكلة لاحقاً.
/// </summary>
public static class ExceptionExtensions
{
    /// <summary>
    /// يستقبل استثناء (Exception) حدث أثناء تنفيذ عملية ويُحوّله إلى Result&lt;T&gt; من نوع الفشل.
    /// يقوم بتسجيل الاستثناء مع التفاصيل الكاملة في ملف السجلات (Logger) باستخدام LogError،
    /// ثم يستدعي دالة MapToUserFriendlyMessage لترجمة رسالة الخطأ التقنية إلى نص عربي واضح.
    /// إذا لم يتعرف على نوع الاستثناء، يستخدم رسالة افتراضية: "حدث خطأ غير متوقع أثناء معالجة الطلب".
    /// مثال: return ex.ToFailureResult&lt;Product&gt;(logger);
    /// </summary>
    public static Result<T> ToFailureResult<T>(this Exception ex, ILogger logger, string defaultUserMessage = "حدث خطأ غير متوقع أثناء معالجة الطلب.")
    {
        logger.LogError(ex, "حدث استثناء في الخدمة: {Message}", ex.Message);
        
        string friendlyMessage = MapToUserFriendlyMessage(ex, defaultUserMessage);
        return Result<T>.Failure(friendlyMessage);
    }
    
    /// <summary>
    /// مثل الدالة أعلاه ولكنها تُرجع Result بدون قيمة (Result وليس Result&lt;T&gt;).
    /// تُستخدم للعمليات التي لا تُرجع قيمة مثل الحذف والتحديث.
    /// تقوم بنفس خطوات التسجيل والترجمة: تسجل الخطأ في Logger،
    /// تترجم رسالة الاستثناء إلى نص عربي، وتُرجِع Result.Failure بالرسالة المترجمة.
    /// مثال: return ex.ToFailureResult(logger);
    /// </summary>
    public static Result ToFailureResult(this Exception ex, ILogger logger, string defaultUserMessage = "حدث خطأ غير متوقع أثناء معالجة الطلب.")
    {
        logger.LogError(ex, "حدث استثناء في الخدمة: {Message}", ex.Message);
        
        string friendlyMessage = MapToUserFriendlyMessage(ex, defaultUserMessage);
        return Result.Failure(friendlyMessage);
    }

    /// <summary>
    /// دالة داخلية خاصة تقوم بترجمة الاستثناء إلى رسالة خطأ مفهومة بالعربية.
    /// تفحص أولاً إذا كان الاستثناء من نوع DbUpdateException (أخطاء تحديث قاعدة البيانات)،
    /// ثم تستخرج الاستثناء الداخلي (InnerException) وتتحقق من كونه SqlException.
    /// بناءً على رقم الخطأ (Number) في SqlException، تحدد نوع المشكلة:
    /// - الأرقام 2601 و 2627: انتهاك قيد فريد (مكرر) — تعرض رسالة مخصصة حسب الجدول (مثل الباركود أو اسم المستخدم).
    /// - الرقم 547: انتهاك قيد مرجعي (ForeignKey) — لا يمكن الحذف لأن السجل مرتبط ببيانات أخرى.
    /// - الرقم 515: إدخال قيمة فارغة في حقل مطلوب (مثل العنوان).
    /// - الأرقام 53 و 4060 و 18456: مشاكل اتصال بقاعدة البيانات.
    /// إذا لم يتطابق أي نمط، تُرجَع رسالة الخطأ الافتراضية المُمرَرة.
    /// </summary>
    private static string MapToUserFriendlyMessage(Exception ex, string defaultUserMessage)
    {
        if (ex is DbUpdateException dbEx)
        {
            var inner = dbEx.InnerException;
            if (inner is SqlException sqlEx)
            {
                switch (sqlEx.Number)
                {
                    case 2601: // Unique index violation
                    case 2627: // Unique constraint violation
                        if (sqlEx.Message.Contains("IX_Products_Barcode"))
                            return "الرمز الشريطي (الباركود) مستخدم بالفعل لمنتج آخر. يرجى استخدام باركود مختلف.";
                        if (sqlEx.Message.Contains("IX_Users_Username"))
                            return "اسم المستخدم هذا مستخدم بالفعل. يرجى اختيار اسم مستخدم آخر.";
                        return "هذا السجل موجود بالفعل في النظام.";
                        
                    case 547: // Foreign key violation
                        if (sqlEx.Message.Contains("DELETE statement conflicted"))
                            return "لا يمكن حذف هذا العنصر لارتباطه بسجلات أخرى في النظام (مثل فواتير أو حركات مالية).";
                        return "لا يمكن إتمام العملية بسبب تعارض البيانات المرتبطة.";
                        
                    case 515: // Cannot insert NULL value
                        if (sqlEx.Message.Contains("Address") && sqlEx.Message.Contains("Suppliers"))
                            return "حقل العنوان مطلوب للمورد. يرجى إدخال العنوان.";
                        if (sqlEx.Message.Contains("Address") && sqlEx.Message.Contains("Customers"))
                            return "حقل العنوان مطلوب للعميل. يرجى إدخال العنوان.";
                        return "أحد الحقول المطلوبة فارغ. يرجى التحقق من إدخال كافة البيانات المطلوبة.";

                    case 53: // SQL Server not found or accessible
                    case 4060: // Cannot open database requested by login
                    case 18456: // Login failed for user
                        return "فشل الاتصال بقاعدة البيانات. يرجى التأكد من تشغيل خادم قاعدة البيانات والتحقق من الاتصال.";
                }
            }
        }

        if (ex is SqlException sqlEx2)
        {
            switch (sqlEx2.Number)
            {
                case 515:
                    if (sqlEx2.Message.Contains("Address") && sqlEx2.Message.Contains("Suppliers"))
                        return "حقل العنوان مطلوب للمورد. يرجى إدخال العنوان.";
                    if (sqlEx2.Message.Contains("Address") && sqlEx2.Message.Contains("Customers"))
                        return "حقل العنوان مطلوب للعميل. يرجى إدخال العنوان.";
                    return "أحد الحقول المطلوبة فارغ. يرجى التحقق من إدخال كافة البيانات المطلوبة.";

                case 53:
                case 4060:
                case 18456:
                    return "فشل الاتصال بقاعدة البيانات. يرجى التأكد من تشغيل خادم قاعدة البيانات والتحقق من الاتصال.";
            }
        }
        
        return defaultUserMessage;
    }
}
