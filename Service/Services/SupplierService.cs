using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

/// <summary>
/// خدمة الموردين — المسؤولة عن إدارة جميع عمليات الموردين في النظام.
/// الموردون هم الجهات التي نشتري منها المنتجات والمواد.
/// تشمل مسؤوليات الخدمة:
/// 1- العمليات الأساسية: إضافة مورد جديد، تعديل بيانات مورد موجود، حذف مورد،
///    وجلب بيانات الموردين (بصيغة DTO للعرض أو Entity كامل للتعديل).
/// 2- إدارة رصيد الموردين: تسجيل دفعات سداد للموردين وتحديث رصيدهم تلقائياً.
/// 3- كشف الحساب: استخراج تقرير مفصل بحركات المورد (فواتير شراء غير مدفوعة ومدفوعات)
///    مع الرصيد التراكمي.
/// جميع عمليات الكتابة (إضافة، تعديل، حذف) تمر عبر Validator للتحقق من صحة البيانات قبل التنفيذ.
/// يتم تسجيل الأخطاء في ملف السجل (Log) عبر ILogger لإمكانية تتبع المشاكل.
/// </summary>
public class SupplierService(IDbContextFactory factory, IValidator<Supplier> validator, ILogger<SupplierService> logger) : ISupplierService
{
    private readonly ILogger<SupplierService> _logger = logger;

    /// <summary>
    /// جلب جميع الموردين المسجلين في قاعدة البيانات وتحويلهم إلى SupplierDto.
    /// تقوم الدالة باستعلام جميع سجلات الموردين وتحويل كل سجل إلى SupplierDto
    /// الذي يحتوي فقط على الحقول المطلوبة للعرض: المعرف، الاسم، الهاتف، العنوان، الرصيد.
    /// يتم استخدام الـ DTO لتجنب إرسال بيانات زائدة وتحسين أداء الاستعلام.
    /// تُستخدم هذه الدالة في شاشة قائمة الموردين الأساسية.
    /// في حال نجحت العملية تُعاد قائمة الموردين. في حال حدوث خطأ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <returns>قائمة تحتوي على جميع الموردين بصيغة SupplierDto (معرف، اسم، هاتف، عنوان، رصيد).</returns>
    public async Task<Result<List<SupplierDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var suppliers = await db.Suppliers
                .Select(s => new SupplierDto(
                    s.Id,
                    s.Name,
                    s.Phone,
                    s.Address,
                    s.Balance
                ))
                .ToListAsync();
            return Result<List<SupplierDto>>.Success(suppliers);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<SupplierDto>>(_logger);
        }
    }

    /// <summary>
    /// جلب مورد محدد عن طريق معرفه وإعادته بصيغة SupplierDto.
    /// تُستخدم عندما نريد عرض تفاصيل مورد معين في واجهة المستخدم.
    /// تقوم بالبحث في قاعدة البيانات عن المورد ذي المعرف المطلوب
    /// وتحويل النتيجة إلى SupplierDto.
    /// إذا لم يُعثر على مورد بهذا المعرف تُعاد قيمة null دون خطأ.
    /// </summary>
    /// <param name="id">معرف المورد (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كائن SupplierDto يحتوي على بيانات المورد إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ.</returns>
    public async Task<Result<SupplierDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var supplier = await db.Suppliers
                .Where(s => s.Id == id)
                .Select(s => new SupplierDto(
                    s.Id,
                    s.Name,
                    s.Phone,
                    s.Address,
                    s.Balance
                ))
                .FirstOrDefaultAsync();
            return Result<SupplierDto?>.Success(supplier);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<SupplierDto?>(_logger);
        }
    }

    /// <summary>
    /// جلب كيان المورد الكامل (Entity) بدلاً من DTO.
    /// الفرق بين هذه الدالة و GetByIdAsync أن هذه الدالة تُعيد كيان Supplier الكامل
    /// بجميع خصائصه (بما في ذلك الخصائص غير الموجودة في SupplierDto).
    /// تُستخدم هذه الدالة بشكل أساسي في:
    /// - واجهات التعديل (Dialog Binding) حيث نحتاج الكيان الكامل للتعديل.
    /// - العمليات التي تحتاج خصائص إضافية غير متوفرة في SupplierDto.
    /// تستخدم طريقة FindAsync للبحث عن الكيان عن طريق المعرف الأساسي (Primary Key).
    /// </summary>
    /// <param name="id">معرف المورد (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كيان Supplier الكامل إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ.</returns>
    public async Task<Result<Supplier?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Suppliers.FindAsync(id);
            return Result<Supplier?>.Success(entity);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Supplier?>(_logger);
        }
    }

    /// <summary>
    /// إضافة مورد جديد إلى النظام.
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة بيانات المورد باستخدام Validator (يتحقق من اسم المورد ورقم الهاتف إلخ).
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ من Validator مباشرة.
    /// 3- إذا نجح التحقق، يُضاف المورد إلى قاعدة البيانات ويتم حفظ التغييرات.
    /// 4- بعد الحفظ، يُعاد كائن SupplierDto يحتوي على بيانات المورد الجديد
    ///    بما في ذلك المعرف (Id) الذي ولّدته قاعدة البيانات تلقائياً.
    /// في حال حدوث خطأ أثناء الحفظ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="entity">كيان المورد المراد إضافته (يحتوي على الاسم والهاتف والعنوان).</param>
    /// <returns>كائن SupplierDto للمورد المُنشأ مع المعرف الجديد (Id). أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<SupplierDto>> CreateAsync(Supplier entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<SupplierDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Suppliers.Add(entity);
            await db.SaveChangesAsync();

            return Result<SupplierDto>.Success(new SupplierDto(
                entity.Id, entity.Name, entity.Phone, entity.Address, entity.Balance));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<SupplierDto>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات مورد موجود في النظام.
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة البيانات المُعدّلة باستخدام Validator.
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ.
    /// 3- إذا نجح التحقق، يتم تحديث بيانات المورد في قاعدة البيانات باستخدام Update.
    /// 4- حفظ التغييرات وإعادة كائن SupplierDto بالبيانات المحدّثة.
    /// ملاحظة مهمة: يجب أن يحتوي الكيان المرسل على المعرف (Id) الصحيح للمورد المطلوب تعديله.
    /// الرصيد لا يتأثر بعملية التعديل (يُدار من خلال فواتير الشراء ودفعات السداد).
    /// </summary>
    /// <param name="entity">كيان المورد بعد التعديل (يجب أن يحتوي على المعرف Id الخاص بالمورد المطلوب تعديله).</param>
    /// <returns>كائن SupplierDto للمورد المحدّث. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<SupplierDto>> UpdateAsync(Supplier entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<SupplierDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Suppliers.Update(entity);
            await db.SaveChangesAsync();

            return Result<SupplierDto>.Success(new SupplierDto(
                entity.Id, entity.Name, entity.Phone, entity.Address, entity.Balance));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<SupplierDto>(_logger);
        }
    }

    /// <summary>
    /// حذف مورد من النظام مع التحقق من عدم وجود ارتباطات تمنع الحذف.
    /// قبل تنفيذ الحذف، تقوم الدالة بالتحقق من:
    /// 1- وجود المورد أصلاً في قاعدة البيانات (إذا لم يُوجد تُعاد رسالة "المورد غير موجود").
    /// 2- عدم وجود فواتير شراء مرتبطة بالمورد — إذا وُجدت فواتير شراء سابقة تمنع الحذف
    ///    لأن ذلك سيؤدي إلى فقدان المرجعية في الفواتير السابقة.
    /// إذا اجتاز المورد جميع الشروط، يتم حذفه نهائياً من قاعدة البيانات.
    /// هذه سياسة أمان لمنع فقدان البيانات المالية والتاريخية المرتبطة بالمورد.
    /// في حال نجاح الحذف تُعاد نتيجة نجاح. في حال الفشل تُعاد رسالة توضيحية.
    /// </summary>
    /// <param name="id">معرف المورد المراد حذفه.</param>
    /// <returns>نتيجة العملية: Success إذا تم الحذف بنجاح، أو Failure مع رسالة توضيحية تشرح سبب رفض الحذف.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Suppliers.FindAsync(id);
            if (entity is null)
                return Result.Failure("المورد غير موجود");

            // التحقق من عدم وجود فواتير شراء مرتبطة بالمورد
            if (await db.PurchaseOrders.AnyAsync(po => po.SupplierId == id))
                return Result.Failure("لا يمكن حذف المورد لأنه لديه فواتير شراء مسجلة");

            db.Suppliers.Remove(entity);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }

    /// <summary>
    /// تسجيل دفعة سداد للمورد مع تحديث رصيده في النظام.
    /// الهدف من هذه الدالة هو توثيق عملية دفع المنشأة لجزء أو كل المبالغ المستحقة للمورد.
    /// تتم العملية ضمن معاملة قاعدة بيانات (Transaction) لضمان التكامل.
    /// الخطوات التفصيلية:
    /// 1- التحقق من صحة قيمة السداد (يجب أن تكون أكبر من صفر).
    /// 2- بدء معاملة قاعدة بيانات.
    /// 3- البحث عن المورد — إذا لم يُوجد تُعاد رسالة خطأ.
    /// 4- التحقق من أن قيمة السداد لا تتجاوز الرصيد الحالي للمورد.
    /// 5- إنشاء سجل في جدول SupplierPayment لتوثيق عملية السداد.
    /// 6- خصم قيمة السداد من رصيد المورد (Balance -= amount).
    /// 7- البحث عن طريقة الدفع "نقدي" في النظام (افتراضية للسداد).
    /// 8- إنشاء سجل دفع عام في جدول Payments كمرجع محاسبي.
    /// 9- حفظ التغييرات مرتين: الأولى للحصول على المعرفات، والثانية لتحديث ReferenceId.
    /// 10- تأكيد المعاملة (Commit).
    /// في حال حدوث خطأ في أي خطوة، يتم التراجع عن المعاملة (Rollback).
    /// </summary>
    /// <param name="supplierId">معرف المورد المستحق عليه الدفع.</param>
    /// <param name="amount">قيمة السداد (يجب أن تكون أكبر من صفر ولا تتجاوز الرصيد الحالي للمورد).</param>
    /// <param name="notes">ملاحظات إضافية عن عملية السداد (اختياري، يمكن أن يكون فارغاً).</param>
    /// <returns>نتيجة العملية: Success إذا تم تسجيل السداد بنجاح وتحديث رصيد المورد. Failure مع رسالة توضيحية في حال وجود خطأ.</returns>
    public async Task<Result> RecordSupplierPaymentAsync(int supplierId, decimal amount, string notes)
    {
        if (amount <= 0)
            return Result.Failure("قيمة السداد يجب أن تكون أكبر من صفر");

        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var supplier = await db.Suppliers.FindAsync(supplierId);
                if (supplier is null)
                    return Result.Failure("المورد غير موجود");

                // التحقق من أن قيمة السداد لا تتجاوز الرصيد الحالي
                if (amount > supplier.Balance)
                    return Result.Failure($"قيمة السداد ({amount:N2}) أكبر من رصيد المورد الحالي ({supplier.Balance:N2})");

                // 1. إنشاء سجل سداد المورد
                var supplierPayment = new SupplierPayment
                {
                    SupplierId = supplierId,
                    Amount = amount,
                    Date = DateTime.Now,
                    Notes = notes
                };
                db.SupplierPayments.Add(supplierPayment);

                // 2. تحديث رصيد المورد بخصم قيمة السداد
                supplier.Balance -= amount;

                var cashPaymentMethod = await db.PaymentMethods.FirstOrDefaultAsync(pm => pm.Name == "نقدي");
                if (cashPaymentMethod == null)
                    return Result.Failure("طريقة الدفع 'نقدي' غير معرفة في النظام");

                // 3. إضافة سجل للمدفوعات العامة كمرجع
                var payment = new Payment
                {
                    Amount = amount,
                    Date = DateTime.Now,
                    PaymentMethodId = cashPaymentMethod.Id,
                    ReferenceType = "SupplierPayment",
                    ReferenceId = 0
                };
                db.Payments.Add(payment);

                await db.SaveChangesAsync();

                // تحديث المعرف المرجعي بعد الحفظ
                payment.ReferenceId = supplierPayment.Id;
                await db.SaveChangesAsync();

                await transaction.CommitAsync();
                return Result.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ex.ToFailureResult(_logger);
            }
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }

    /// <summary>
    /// استخراج كشف حساب (Account Statement) للمورد في نطاق تاريخي محدد.
    /// الهدف من هذه الدالة هو توفير تقرير مالي شامل يوضح جميع الحركات المالية
    /// المرتبطة بالمورد مع الرصيد التراكمي.
    /// آلية العمل بالتفصيل:
    /// 1- التحقق من وجود المورد في قاعدة البيانات — إذا لم يُوجد تُعاد رسالة خطأ.
    /// 2- حساب الرصيد الافتتاحي قبل تاريخ البداية:
    ///    a- مجموع قيم جميع فواتير الشراء غير المدفوعة قبل تاريخ البداية.
    ///    b- مجموع جميع دفعات السداد للمورد قبل تاريخ البداية.
    ///    c- الرصيد الافتتاحي = إجمالي المشتريات غير المدفوعة - إجمالي المدفوعات.
    /// 3- جلب فواتير الشراء غير المدفوعة في النطاق التاريخي (تسجل كـ Debit/مدين).
    /// 4- جلب دفعات السداد في النطاق التاريخي (تسجل كـ Credit/دائن).
    /// 5- دمج الحركات وترتيبها تصاعدياً حسب التاريخ.
    /// 6- إضافة سطر الرصيد الافتتاحي في بداية كشف الحساب.
    /// 7- حساب الرصيد التراكمي بعد كل حركة (الرصيد السابق + Debit - Credit).
    /// 8- إعادة قائمة LedgerTransactionDto.
    /// هذه الدالة أساسية لإدارة العلاقات مع الموردين وفهم تاريخنا المالي معهم.
    /// </summary>
    /// <param name="supplierId">معرف المورد المطلوب استخراج كشف الحساب له.</param>
    /// <param name="startDate">بداية النطاق التاريخي المطلوب.</param>
    /// <param name="endDate">نهاية النطاق التاريخي المطلوب.</param>
    /// <returns>قائمة من LedgerTransactionDto تحتوي على: التاريخ، الوصف، المبلغ المدين، المبلغ الدائن، والرصيد التراكمي بعد كل حركة. أول سطر هو الرصيد الافتتاحي.</returns>
    public async Task<Result<List<LedgerTransactionDto>>> GetAccountStatementAsync(int supplierId, DateTime startDate, DateTime endDate)
    {
        try
        {
            using var db = factory.Create();
            var supplierExists = await db.Suppliers.AnyAsync(s => s.Id == supplierId);
            if (!supplierExists)
                return Result<List<LedgerTransactionDto>>.Failure("المورد غير موجود");

            // 1. حساب الرصيد قبل تاريخ البداية (مجموع المشتريات غير المدفوعة - مجموع المدفوعات)
            var prePurchasesSum = await db.PurchaseOrders
                .Where(po => po.SupplierId == supplierId && po.OrderDate < startDate && po.PaymentStatus != "Paid")
                .SumAsync(po => po.Total);

            var prePaymentsSum = await db.SupplierPayments
                .Where(p => p.SupplierId == supplierId && p.Date < startDate)
                .SumAsync(p => p.Amount);

            decimal startingBalance = prePurchasesSum - prePaymentsSum;

            // 2. جلب فواتير الشراء غير المدفوعة في النطاق التاريخي
            var purchases = await db.PurchaseOrders
                .Where(po => po.SupplierId == supplierId && po.OrderDate >= startDate && po.OrderDate <= endDate && po.PaymentStatus != "Paid")
                .Select(po => new {
                    Date = po.OrderDate,
                    Description = $"فاتورة شراء رقم #{po.Id}",
                    Debit = po.Total,
                    Credit = 0m
                })
                .ToListAsync();

            // 3. جلب المدفوعات للمورد في النطاق التاريخي
            var payments = await db.SupplierPayments
                .Where(p => p.SupplierId == supplierId && p.Date >= startDate && p.Date <= endDate)
                .Select(p => new {
                    Date = p.Date,
                    Description = string.IsNullOrEmpty(p.Notes) ? "سداد دفعة للمورد" : $"سداد دفعة للمورد - {p.Notes}",
                    Debit = 0m,
                    Credit = p.Amount
                })
                .ToListAsync();

            // 4. الدمج والترتيب زمنياً
            var transactions = purchases.Select(p => new { p.Date, p.Description, p.Debit, p.Credit })
                .Concat(payments.Select(p => new { p.Date, p.Description, p.Debit, p.Credit }))
                .OrderBy(t => t.Date)
                .ToList();

            var ledger = new List<LedgerTransactionDto>();

            // إضافة الرصيد السابق كأول سطر في كشف الحساب
            ledger.Add(new LedgerTransactionDto(
                startDate,
                "رصيد سابق / افتتاحي",
                0,
                0,
                startingBalance
            ));

            // حساب الرصيد التراكمي لكل حركة
            decimal currentBalance = startingBalance;
            foreach (var t in transactions)
            {
                currentBalance += t.Debit - t.Credit;
                ledger.Add(new LedgerTransactionDto(
                    t.Date,
                    t.Description,
                    t.Debit,
                    t.Credit,
                    currentBalance
                ));
            }

            return Result<List<LedgerTransactionDto>>.Success(ledger);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<LedgerTransactionDto>>(_logger);
        }
    }
}
