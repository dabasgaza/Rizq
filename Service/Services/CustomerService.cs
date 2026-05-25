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
/// خدمة العملاء — المسؤولة عن إدارة جميع عمليات العملاء في النظام.
/// تشمل مسؤوليات هذه الخدمة:
/// 1- العمليات الأساسية: إضافة عميل جديد، تعديل بيانات عميل موجود، حذف عميل، وجلب بيانات العملاء.
/// 2- إدارة ديون العملاء: تسجيل دفعات سداد الديون وتحديث رصيد العميل تلقائياً.
/// 3- كشف الحساب: استخراج تقرير مفصل بحركات العميل (مشتريات آجلة ومدفوعات) مع الرصيد التراكمي.
/// جميع عمليات الكتابة (إضافة، تعديل، حذف) تمر عبر Validator للتحقق من صحة البيانات قبل التنفيذ.
/// يتم تسجيل الأخطاء في ملف السجل (Log) عبر ILogger لإمكانية تتبع المشاكل.
/// </summary>
public class CustomerService(IDbContextFactory factory, IValidator<Customer> validator, ILogger<CustomerService> logger) : ICustomerService
{
    private readonly ILogger<CustomerService> _logger = logger;

    /// <summary>
    /// جلب جميع العملاء المسجلين في قاعدة البيانات وتحويلهم إلى كائنات CustomerDto.
    /// دالة الاستعلام الرئيسية التي تُستخدم في شاشة قائمة العملاء.
    /// تقوم بفتح اتصال بقاعدة البيانات، ثم استعلام جميع سجلات العملاء
    /// وتحويل كل سجل إلى CustomerDto الذي يحتوي فقط على الحقول المطلوبة للعرض
    /// (المعرف، الاسم، الهاتف، العنوان، إجمالي الدين، حد الائتمان).
    /// يتم استخدام الـ DTO لتجنب إرسال بيانات زائدة أو حساسة إلى واجهة المستخدم
    /// وتحسين أداء الاستعلام عن طريق إسقاط الحقول غير الضرورية (Projection).
    /// في حال نجحت العملية تُعاد قائمة العملاء. في حال حدوث خطأ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <returns>قائمة تحتوي على جميع العملاء بصيغة CustomerDto (معرف، اسم، هاتف، عنوان، إجمالي الدين، حد الائتمان).</returns>
    public async Task<Result<List<CustomerDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var customers = await db.Customers
                .Select(c => new CustomerDto(
                    c.Id,
                    c.Name,
                    c.Phone,
                    c.Address,
                    c.TotalDebt,
                    c.CreditLimit
                ))
                .ToListAsync();
            return Result<List<CustomerDto>>.Success(customers);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<CustomerDto>>(_logger);
        }
    }

    /// <summary>
    /// جلب بيانات عميل محدد عن طريق معرفه (Id) وإعادتها بصيغة CustomerDto.
    /// تُستخدم هذه الدالة عندما نريد عرض بيانات عميل معين في شاشة التفاصيل
    /// أو عند اختيار عميل في فاتورة مبيعات.
    /// تقوم بالبحث في قاعدة البيانات عن العميل ذي المعرف المطلوب،
    /// وتحويل النتيجة إلى CustomerDto لعرض الحقول الأساسية فقط.
    /// إذا لم يُعثر على عميل بهذا المعرف، تُعاد قيمة فارغة (null) دون خطأ.
    /// في حال حدوث مشكلة في قاعدة البيانات يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="id">معرف العميل (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كائن CustomerDto يحتوي على بيانات العميل إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ في حال حدوث مشكلة.</returns>
    public async Task<Result<CustomerDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var customer = await db.Customers
                .Where(c => c.Id == id)
                .Select(c => new CustomerDto(
                    c.Id,
                    c.Name,
                    c.Phone,
                    c.Address,
                    c.TotalDebt,
                    c.CreditLimit
                ))
                .FirstOrDefaultAsync();
            return Result<CustomerDto?>.Success(customer);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<CustomerDto?>(_logger);
        }
    }

    /// <summary>
    /// جلب كيان العميل الكامل (Entity) بدلاً من DTO.
    /// الفرق بين هذه الدالة و GetByIdAsync أن هذه الدالة تُعيد كيان Customer الكامل
    /// بجميع خصائصه (بما في ذلك الخصائص غير الموجودة في DTO).
    /// تُستخدم هذه الدالة بشكل أساسي في:
    /// - واجهات التعديل (Dialog Binding) حيث نحتاج الكيان الكامل للتعديل.
    /// - العمليات التي تحتاج خصائص إضافية غير متوفرة في CustomerDto.
    /// تستخدم طريقة FindAsync للبحث عن الكيان عن طريق المعرف الأساسي (Primary Key).
    /// إذا لم يُعثر على العميل تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف العميل (رقم فريد) المراد البحث عنه.</param>
    /// <returns>كيان Customer الكامل إذا وُجد، أو null إذا لم يُعثر عليه. أو رسالة خطأ في حال وجود مشكلة.</returns>
    public async Task<Result<Customer?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Customers.FindAsync(id);
            return Result<Customer?>.Success(entity);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Customer?>(_logger);
        }
    }

    /// <summary>
    /// إضافة عميل جديد إلى النظام.
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة بيانات العميل باستخدام Validator (يتحقق من اسم العميل ورقم الهاتف إلخ).
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ من Validator مباشرة (مثلاً "اسم العميل مطلوب").
    /// 3- إذا نجح التحقق، يُضاف العميل إلى قاعدة البيانات ويتم حفظ التغييرات.
    /// 4- بعد الحفظ، يُعاد كائن CustomerDto يحتوي على بيانات العميل الجديد
    ///    بما في ذلك المعرف (Id) الذي ولّدته قاعدة البيانات تلقائياً.
    /// في حال حدوث خطأ أثناء الحفظ (مثلاً مشكلة اتصال) يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="entity">كيان العميل المراد إضافته (يحتوي على الاسم والهاتف والعنوان وحد الائتمان). يجب أن يكون الاسم غير فارغ.</param>
    /// <returns>كائن CustomerDto للعميل المُنشأ مع المعرف الجديد (Id). أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<CustomerDto>> CreateAsync(Customer entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<CustomerDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Customers.Add(entity);
            await db.SaveChangesAsync();

            return Result<CustomerDto>.Success(new CustomerDto(
                entity.Id, entity.Name, entity.Phone, entity.Address, entity.TotalDebt, entity.CreditLimit));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<CustomerDto>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات عميل موجود في النظام.
    /// الخطوات التي تمر بها العملية:
    /// 1- التحقق من صحة البيانات المُعدّلة باستخدام Validator (نفس التحقق المستخدم في الإضافة).
    /// 2- إذا فشل التحقق، تُعاد رسالة الخطأ.
    /// 3- إذا نجح التحقق، يتم تحديث بيانات العميل في قاعدة البيانات باستخدام Update.
    /// 4- حفظ التغييرات وإعادة كائن CustomerDto بالبيانات المحدّثة.
    /// ملاحظة مهمة: يجب أن يحتوي الكيان المرسل على المعرف (Id) الصحيح للعميل المطلوب تعديله.
    /// هذه الدالة تستبدل جميع قيم العميل بالقيم الجديدة المرسلة (وليس دمجاً جزئياً).
    /// في حال حدوث خطأ أثناء الحفظ يُسجل الخطأ وتُعاد رسالة فشل.
    /// </summary>
    /// <param name="entity">كيان العميل بعد التعديل (يجب أن يحتوي على المعرف Id الخاص بالعميل المطلوب تعديله).</param>
    /// <returns>كائن CustomerDto للعميل المحدّث. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<CustomerDto>> UpdateAsync(Customer entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<CustomerDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Customers.Update(entity);
            await db.SaveChangesAsync();

            return Result<CustomerDto>.Success(new CustomerDto(
                entity.Id, entity.Name, entity.Phone, entity.Address, entity.TotalDebt, entity.CreditLimit));
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<CustomerDto>(_logger);
        }
    }

    /// <summary>
    /// حذف عميل من النظام مع التحقق من عدم وجود ارتباطات تمنع الحذف.
    /// قبل تنفيذ الحذف، تقوم الدالة بالتحقق من:
    /// 1- وجود العميل أصلاً في قاعدة البيانات (إذا لم يُوجد تُعاد رسالة "العميل غير موجود").
    /// 2- عدم وجود فواتير مبيعات مرتبطة بالعميل — إذا وُجدت مبيعات تمنع الحذف
    ///    لأن ذلك سيؤدي إلى فقدان المرجعية في الفواتير السابقة.
    /// 3- عدم وجود مدفوعات ديون مسجلة للعميل — إذا وُجدت مدفوعات سابقة تمنع الحذف.
    /// إذا اجتاز العميل جميع الشروط، يتم حذفه نهائياً من قاعدة البيانات.
    /// هذه سياسة أمان لمنع فقدان البيانات المالية والتاريخية المرتبطة بالعميل.
    /// في حال نجاح الحذف تُعاد نتيجة نجاح. في حال الفشل تُعاد رسالة توضيحية.
    /// </summary>
    /// <param name="id">معرف العميل المراد حذفه (رقم فريد).</param>
    /// <returns>نتيجة العملية: Success إذا تم الحذف بنجاح، أو Failure مع رسالة توضيحية تشرح سبب رفض الحذف.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Customers.FindAsync(id);
            if (entity is null)
                return Result.Failure("العميل غير موجود");

            // التحقق من عدم وجود مبيعات مرتبطة بالعميل
            if (await db.Sales.AnyAsync(s => s.CustomerId == id))
                return Result.Failure("لا يمكن حذف العميل لأنه لديه مبيعات مسجلة");

            // التحقق من عدم وجود مدفوعات ديون للعميل
            if (await db.CustomerDebtPayments.AnyAsync(d => d.CustomerId == id))
                return Result.Failure("لا يمكن حذف العميل لأن لديه مدفوعات ديون مرتبطة");

            db.Customers.Remove(entity);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult(_logger);
        }
    }

    /// <summary>
    /// تسجيل دفعة سداد ديون مقدمة من العميل مع تحديث رصيد دينه في النظام.
    /// الهدف من هذه الدالة هو توثيق عملية دفع العميل لجزء أو كل ديونه المستحقة عليه.
    /// تتم العملية ضمن معاملة قاعدة بيانات (Transaction) لضمان التكامل — إما أن تنجح كل الخطوات
    /// أو تفشل جميعاً دون أن تترك البيانات في حالة غير متسقة.
    /// الخطوات التفصيلية:
    /// 1- التحقق من صحة قيمة السداد (يجب أن تكون أكبر من صفر).
    /// 2- بدء معاملة قاعدة بيانات.
    /// 3- البحث عن العميل — إذا لم يُوجد تُعاد رسالة خطأ.
    /// 4- التحقق من أن قيمة السداد لا تتجاوز إجمالي الدين الحالي للعميل.
    /// 5- إنشاء سجل في جدول CustomerDebtPayment لتوثيق عملية السداد.
    /// 6- خصم قيمة السداد من إجمالي دين العميل (TotalDebt -= amount).
    /// 7- البحث عن طريقة الدفع "نقدي" في النظام (افتراضية للسداد).
    /// 8- إنشاء سجل دفع عام في جدول Payments كمرجع محاسبي.
    /// 9- حفظ التغييرات مرتين: الأولى للحصول على المعرفات، والثانية لتحديث ReferenceId.
    /// 10- تأكيد المعاملة (Commit).
    /// في حال حدوث خطأ في أي خطوة، يتم التراجع عن المعاملة (Rollback) وإعادة كل شيء كما كان.
    /// </summary>
    /// <param name="customerId">معرف العميل الذي قام بالسداد.</param>
    /// <param name="amount">قيمة السداد (يجب أن تكون أكبر من صفر ولا تتجاوز إجمالي دين العميل).</param>
    /// <param name="notes">ملاحظات إضافية عن عملية السداد (اختياري، يمكن أن يكون فارغاً).</param>
    /// <returns>نتيجة العملية: Success إذا تم تسجيل السداد بنجاح وتحديث رصيد العميل. Failure مع رسالة توضيحية في حال وجود خطأ.</returns>
    public async Task<Result> RecordDebtPaymentAsync(int customerId, decimal amount, string notes)
    {
        // التحقق من صحة قيمة الدفع
        if (amount <= 0)
            return Result.Failure("قيمة السداد يجب أن تكون أكبر من صفر");

        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var customer = await db.Customers.FindAsync(customerId);
                if (customer is null)
                    return Result.Failure("العميل غير موجود");

                // التحقق من أن قيمة السداد لا تتجاوز إجمالي الدين الحالي
                if (amount > customer.TotalDebt)
                    return Result.Failure($"قيمة السداد ({amount:N2}) أكبر من إجمالي الدين الحالي للعميل ({customer.TotalDebt:N2})");

                // 1. إنشاء سجل سداد دين العميل
                var debtPayment = new CustomerDebtPayment
                {
                    CustomerId = customerId,
                    Amount = amount,
                    Date = DateTime.Now,
                    Notes = notes
                };
                db.CustomerDebtPayments.Add(debtPayment);

                // 2. تحديث إجمالي دين العميل بخصم قيمة السداد
                customer.TotalDebt -= amount;

                var cashPaymentMethod = await db.PaymentMethods.FirstOrDefaultAsync(pm => pm.Name == "نقدي");
                if (cashPaymentMethod == null)
                    return Result.Failure("طريقة الدفع 'نقدي' غير معرفة في النظام");

                // 3. إضافة سجل للمدفوعات العامة (Payment) كمرجع
                var payment = new Payment
                {
                    Amount = amount,
                    Date = DateTime.Now,
                    PaymentMethodId = cashPaymentMethod.Id, // السداد يكون نقداً بشكل افتراضي
                    ReferenceType = "CustomerDebtPayment",
                    ReferenceId = 0
                };
                db.Payments.Add(payment);

                await db.SaveChangesAsync();

                // تحديث ReferenceId بالمعرف الناتج عن الحفظ الأول
                payment.ReferenceId = debtPayment.Id;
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
    /// استخراج كشف حساب (Account Statement) للعميل في نطاق تاريخي محدد.
    /// الهدف من هذه الدالة هو توفير تقرير مالي شامل يوضح جميع الحركات المالية
    /// المرتبطة بالعميل مع الرصيد التراكمي في كل فترة.
    /// آلية العمل بالتفصيل:
    /// 1- التحقق من وجود العميل في قاعدة البيانات — إذا لم يُوجد تُعاد رسالة خطأ.
    /// 2- حساب الرصيد الافتتاحي قبل تاريخ البداية:
    ///    a- مجموع قيم جميع فواتير المبيعات الآجلة قبل تاريخ البداية.
    ///    b- مجموع جميع دفعات السداد قبل تاريخ البداية.
    ///    c- الرصيد الافتتاحي = إجمالي المبيعات الآجلة السابقة - إجمالي المدفوعات السابقة.
    /// 3- جلب فواتير المبيعات الآجلة في النطاق التاريخي المحدد (تسجل كـ Debit/مدين).
    /// 4- جلب دفعات السداد في النطاق التاريخي المحدد (تسجل كـ Credit/دائن).
    /// 5- دمج الحركات (المبيعات والمدفوعات) وترتيبها تصاعدياً حسب التاريخ.
    /// 6- إضافة سطر الرصيد الافتتاحي في بداية كشف الحساب.
    /// 7- حساب الرصيد التراكمي بعد كل حركة (الرصيد السابق + Debit - Credit).
    /// 8- إعادة قائمة LedgerTransactionDto التي تحتوي على كل حركة مع الرصيد التراكمي.
    /// هذه الدالة أساسية لإدارة العلاقات مع العملاء وفهم تاريخهم المالي مع المنشأة.
    /// </summary>
    /// <param name="customerId">معرف العميل المطلوب استخراج كشف الحساب له.</param>
    /// <param name="startDate">بداية النطاق التاريخي المطلوب (يتم تضمين الحركات من هذا التاريخ فصاعداً).</param>
    /// <param name="endDate">نهاية النطاق التاريخي المطلوب (يتم تضمين الحركات حتى هذا التاريخ).</param>
    /// <returns>قائمة من LedgerTransactionDto تحتوي على: التاريخ، الوصف، المبلغ المدين، المبلغ الدائن، والرصيد التراكمي بعد كل حركة. يُعاد أول سطر كرصيد افتتاحي قبل تاريخ البداية.</returns>
    public async Task<Result<List<LedgerTransactionDto>>> GetAccountStatementAsync(int customerId, DateTime startDate, DateTime endDate)
    {
        try
        {
            using var db = factory.Create();
            var customerExists = await db.Customers.AnyAsync(c => c.Id == customerId);
            if (!customerExists)
                return Result<List<LedgerTransactionDto>>.Failure("العميل غير موجود");

            // 1. حساب الرصيد قبل تاريخ البداية (مجموع المشتريات الآجلة - مجموع المدفوعات)
            var preSalesSum = await db.Sales
                .Where(s => s.CustomerId == customerId && s.SaleDate < startDate && s.PaymentMethod != null && s.PaymentMethod.Name == "آجل")
                .SumAsync(s => s.Total);

            var prePaymentsSum = await db.CustomerDebtPayments
                .Where(p => p.CustomerId == customerId && p.Date < startDate)
                .SumAsync(p => p.Amount);

            decimal startingBalance = preSalesSum - prePaymentsSum;

            // 2. جلب المبيعات الآجلة في النطاق التاريخي
            var sales = await db.Sales
                .Where(s => s.CustomerId == customerId && s.SaleDate >= startDate && s.SaleDate <= endDate && s.PaymentMethod != null && s.PaymentMethod.Name == "آجل")
                .Select(s => new {
                    Date = s.SaleDate,
                    Description = $"فاتورة مبيعات رقم #{s.Id}",
                    Debit = s.Total,
                    Credit = 0m
                })
                .ToListAsync();

            // 3. جلب المدفوعات في النطاق التاريخي
            var payments = await db.CustomerDebtPayments
                .Where(p => p.CustomerId == customerId && p.Date >= startDate && p.Date <= endDate)
                .Select(p => new {
                    Date = p.Date,
                    Description = string.IsNullOrEmpty(p.Notes) ? "سداد دفعة دين" : $"سداد دفعة دين - {p.Notes}",
                    Debit = 0m,
                    Credit = p.Amount
                })
                .ToListAsync();

            // 4. دمج الحركات وترتيبها زمنياً
            var transactions = sales.Select(s => new { s.Date, s.Description, s.Debit, s.Credit })
                .Concat(payments.Select(p => new { p.Date, p.Description, p.Debit, p.Credit }))
                .OrderBy(t => t.Date)
                .ToList();

            var ledger = new List<LedgerTransactionDto>();

            // إضافة الرصيد الافتتاحي كأول سطر في كشف الحساب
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
