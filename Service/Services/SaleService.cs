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
/// خدمة المبيعات — المسؤولة عن إدارة دورة حياة فواتير البيع بالكامل في النظام.
/// هذه الخدمة هي الأكثر تعقيداً في النظام لأنها تتعامل مع:
/// 1- إنشاء فاتورة بيع جديدة:
///    a- خصم المخزون باستراتيجية FIFO (أول وارد يصرف أولاً) عبر الباتشات.
///    b- معالجة المبيعات الآجلة (تحديث ديون العملاء والتحقق من حد الائتمان).
///    c- التعامل مع المبيعات النقدية والعادية.
/// 2- تعديل فاتورة موجودة:
///    a- إرجاع المخزون والديون للحالة السابقة.
///    b- إعادة تطبيق التغييرات الجديدة مع التحقق من توفر الكميات وحد الائتمان.
/// 3- حذف فاتورة:
///    a- استرجاع الكميات إلى المخزون والباتشات.
///    b- إلغاء ديون العميل للفواتير الآجلة.
/// جميع عمليات الكتابة (إضافة، تعديل، حذف) تتم ضمن معاملة قاعدة بيانات (Transaction)
/// لضمان التكامل — إما أن تنجح كل الخطوات أو تفشل جميعاً.
/// المبيعات الآجلة تزيد من ديون العميل وتخضع لحد الائتمان المحدد لكل عميل.
/// </summary>
public class SaleService(IDbContextFactory factory, IValidator<Sale> validator, ILogger<SaleService> logger) : ISaleService
{
    private readonly ILogger<SaleService> _logger = logger;

    /// <summary>
    /// جلب جميع فواتير المبيعات من قاعدة البيانات وتحويلها إلى SaleDto.
    /// تقوم الدالة باستعلام جميع سجلات المبيعات وتحويل كل فاتورة إلى DTO يحتوي على:
    /// المعرف، تاريخ البيع، اسم العميل (أو "عميل نقدي" إذا لم يُحدد عميل)،
    /// الإجمالي، واسم طريقة الدفع.
    /// إذا كان العميل غير معروف (null) يُعرض "عميل نقدي".
    /// تُستخدم هذه الدالة في شاشة قائمة فواتير المبيعات الأساسية.
    /// </summary>
    /// <returns>قائمة SaleDto تحتوي على جميع فواتير المبيعات مع اسم العميل وطريقة الدفع.</returns>
    public async Task<Result<List<SaleDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var sales = await db.Sales
                .Select(s => new SaleDto(
                    s.Id,
                    s.SaleDate,
                    s.Customer == null ? "عميل نقدي" : s.Customer.Name,
                    s.Total,
                    s.PaymentMethod == null ? string.Empty : s.PaymentMethod.Name
                ))
                .ToListAsync();
            return Result<List<SaleDto>>.Success(sales);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<SaleDto>>(_logger);
        }
    }

    /// <summary>
    /// جلب فاتورة مبيعات محددة عن طريق معرفها وإعادتها بصيغة SaleDto.
    /// تُستخدم عندما يختار المستخدم فاتورة معينة من القائمة لعرض تفاصيلها الأساسية.
    /// إذا لم تُعثر فاتورة بهذا المعرف تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف فاتورة المبيعات (رقم فريد) المراد البحث عنها.</param>
    /// <returns>كائن SaleDto يحتوي على بيانات الفاتورة إذا وُجدت، أو null إذا لم تُعثر. أو رسالة خطأ.</returns>
    public async Task<Result<SaleDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var sale = await db.Sales
                .Where(s => s.Id == id)
                .Select(s => new SaleDto(
                    s.Id,
                    s.SaleDate,
                    s.Customer == null ? "عميل نقدي" : s.Customer.Name,
                    s.Total,
                    s.PaymentMethod == null ? string.Empty : s.PaymentMethod.Name
                ))
                .FirstOrDefaultAsync();
            return Result<SaleDto?>.Success(sale);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<SaleDto?>(_logger);
        }
    }

    /// <summary>
    /// إنشاء فاتورة بيع جديدة — العملية الأكثر تعقيداً في النظام.
    /// تتم العملية ضمن معاملة (Transaction) واحدة وتشمل الخطوات التالية:
    /// 1- التحقق من صحة بيانات الفاتورة عبر Validator.
    /// 2- تعيين تاريخ الفاتورة (تاريخ اليوم إذا لم يُحدد).
    /// 3- بدء معاملة قاعدة بيانات.
    /// 4- معالجة طريقة الدفع:
    ///    a- البحث عن طريقة الدفع والتحقق من وجودها.
    ///    b- إذا كانت طريقة الدفع "آجل":
    ///       - التأكد من اختيار عميل (المبيعات الآجلة تتطلب عميلاً).
    ///       - التحقق من وجود العميل.
    ///       - التحقق من عدم تجاوز حد الائتمان (CreditLimit).
    ///       - زيادة إجمالي دين العميل (TotalDebt) بقيمة الفاتورة.
    ///       - تعيين حالة الفاتورة إلى "Debt".
    ///    c- إذا كانت طريقة الدفع غير آجل (نقدي، بطاقة، إلخ):
    ///       - تعيين حالة الفاتورة إلى "Paid".
    /// 5- لكل صنف في الفاتورة — تحديث المخزون باستراتيجية FIFO:
    ///    a- التحقق من وجود المنتج وأنه نشط.
    ///    b- التأكد من توفر الكمية المطلوبة في المخزون.
    ///    c- خصم الكمية من المخزون الكلي للمنتج.
    ///    d- خصم الكمية من الباتشات (التشغيلات) الأقرب انتهاء صلاحية أولاً (FIFO).
    /// 6- إضافة الفاتورة إلى قاعدة البيانات وحفظ التغييرات.
    /// 7- تأكيد المعاملة (Commit).
    /// في حال حدوث خطأ في أي خطوة (مثل عدم توفر كمية، تجاوز حد الائتمان، منتج غير نشط)
    /// يتم التراجع عن المعاملة (Rollback) وإعادة كل شيء كما كان.
    /// </summary>
    /// <param name="entity">كيان فاتورة البيع مع الأصناف (Items) المراد بيعها. كل صنف يحتوي على المنتج والكمية والسعر.</param>
    /// <returns>SaleDto للفاتورة المُنشأة مع اسم العميل وطريقة الدفع. أو رسالة خطأ توضيحية تشرح سبب الرفض.</returns>
    public async Task<Result<SaleDto>> CreateAsync(Sale entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<SaleDto>.Failure(validation.Error!);

        try
        {
            entity.SaleDate = entity.SaleDate == default ? DateTime.Now : entity.SaleDate;

            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                // 1. معالجة البيع الآجل والديون
                var paymentMethod = await db.PaymentMethods.FindAsync(entity.PaymentMethodId);
                if (paymentMethod == null)
                    return Result<SaleDto>.Failure("طريقة الدفع المحددة غير موجودة");

                if (paymentMethod.Name == "آجل")
                {
                    if (!entity.CustomerId.HasValue)
                        return Result<SaleDto>.Failure("يجب اختيار عميل للمبيعات الآجلة");

                    var customer = await db.Customers.FindAsync(entity.CustomerId.Value);
                    if (customer is null)
                        return Result<SaleDto>.Failure("العميل المحدد غير موجود");

                    // التحقق من عدم تجاوز حد الائتمان للعميل
                    if (customer.CreditLimit > 0 && (customer.TotalDebt + entity.Total) > customer.CreditLimit)
                    {
                        return Result<SaleDto>.Failure($"لا يمكن إتمام البيع الآجل. الرصيد بعد العملية ({customer.TotalDebt + entity.Total:N2}) سيتجاوز حد ائتمان الزبون ({customer.CreditLimit:N2})");
                    }

                    customer.TotalDebt += entity.Total;
                    entity.Status = "Debt";
                }
                else
                {
                    entity.Status = "Paid";
                }

                // 2. تحديث المخزون لكل صنف في الفاتورة
                foreach (var item in entity.Items)
                {
                    var product = await db.Products.FindAsync(item.ProductId);
                    if (product is null)
                        return Result<SaleDto>.Failure("أحد المنتجات المحددة غير موجود");

                    if (!product.IsActive)
                        return Result<SaleDto>.Failure($"المنتج '{product.Name}' غير نشط حالياً");

                    // التأكد من توفر الكمية المطلوبة
                    if (product.CurrentStock < item.Quantity)
                        return Result<SaleDto>.Failure($"الكمية المطلوبة من الصنف '{product.Name}' غير متوفرة. المتاح: {product.CurrentStock}");

                    // خصم من المخزون الكلي للمنتج
                    product.CurrentStock -= item.Quantity;

                    // خصم من كميات التشغيلات/البتشات (FIFO) — الأقرب انتهاء صلاحية أولاً
                    var batches = await db.ProductBatches
                        .Where(b => b.ProductId == product.Id && b.Quantity > 0)
                        .OrderBy(b => b.ExpiryDate)
                        .ThenBy(b => b.ProductionDate)
                        .ToListAsync();

                    if (batches.Count > 0)
                    {
                        decimal remainingQty = item.Quantity;
                        foreach (var batch in batches)
                        {
                            if (remainingQty <= 0) break;

                            if (batch.Quantity >= remainingQty)
                            {
                                batch.Quantity -= remainingQty;
                                item.ProductBatchId = batch.Id;
                                remainingQty = 0;
                            }
                            else
                            {
                                remainingQty -= batch.Quantity;
                                batch.Quantity = 0;
                                item.ProductBatchId = batch.Id;
                            }
                        }
                    }
                }

                db.Sales.Add(entity);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                // جلب اسم العميل لإرجاعه في الـ DTO
                string customerName = "عميل نقدي";
                if (entity.CustomerId.HasValue)
                {
                    var cust = await db.Customers.FindAsync(entity.CustomerId.Value);
                    if (cust != null) customerName = cust.Name;
                }

                return Result<SaleDto>.Success(new SaleDto(
                    entity.Id,
                    entity.SaleDate,
                    customerName,
                    entity.Total,
                    paymentMethod.Name));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ex.ToFailureResult<SaleDto>(_logger);
            }
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<SaleDto>(_logger);
        }
    }

    /// <summary>
    /// جلب كيان فاتورة المبيعات الكامل مع جميع العلاقات المرتبطة بها.
    /// تقوم الدالة بتحميل الكيان مع:
    /// - العميل (Customer) عبر Include.
    /// - أصناف الفاتورة (Items) عبر Include.
    /// - طريقة الدفع (PaymentMethod) عبر Include.
    /// يُستخدم هذا التحميل الكامل في:
    /// - شاشة عرض تفاصيل الفاتورة.
    /// - تعديل الفاتورة (يلزم الكيان الكامل مع الأصناف لعملية التحديث).
    /// - طباعة الفاتورة.
    /// إذا لم تُعثر الفاتورة تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف فاتورة المبيعات (رقم فريد).</param>
    /// <returns>كيان Sale الكامل مع العميل والأصناف وطريقة الدفع. أو null إذا لم تُعثر. أو رسالة خطأ.</returns>
    public async Task<Result<Sale?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Sales
                .Include(s => s.Customer)
                .Include(s => s.Items)
                .Include(s => s.PaymentMethod)
                .FirstOrDefaultAsync(s => s.Id == id);
            return Result<Sale?>.Success(entity);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<Sale?>(_logger);
        }
    }

    /// <summary>
    /// تعديل فاتورة مبيعات موجودة — عملية معقدة تتم على مرحلتين ضمن معاملة واحدة.
    /// المرحلة الأولى — إرجاع الحالة السابقة (Undo):
    /// 1- جلب الفاتورة الأصلية مع الأصناف وطريقة الدفع من قاعدة البيانات.
    /// 2- إرجاع الكميات إلى المخزون لكل صنف في الفاتورة الأصلية.
    /// 3- إرجاع الكميات إلى الباتشات (ProductBatch) لكل صنف.
    /// 4- إلغاء ديون العميل الأصلي إذا كانت الفاتورة الأصلية آجلة.
    /// المرحلة الثانية — تطبيق التغييرات الجديدة (Redo):
    /// 5- التحقق من طريقة الدفع الجديدة وتحديث ديون العميل الجديد مع التحقق من حد الائتمان.
    /// 6- لكل صنف في الفاتورة المعدّلة:
    ///    a- التحقق من وجود المنتج وأنه نشط.
    ///    b- التأكد من توفر الكمية المطلوبة بعد إرجاع الكميات القديمة.
    ///    c- خصم الكمية الجديدة من المخزون الكلي.
    ///    d- خصم الكمية الجديدة من الباتشات باستراتيجية FIFO.
    /// 7- تحديث خصائص الفاتورة الرئيسية (العميل، التاريخ، الإجمالي، الخصم، طريقة الدفع).
    /// 8- إزالة الأصناف القديمة وإضافة الأصناف الجديدة.
    /// 9- حفظ التغييرات وتأكيد المعاملة.
    /// في حال حدوث خطأ في أي مرحلة يتم التراجع عن المعاملة بالكامل.
    /// </summary>
    /// <param name="entity">كيان الفاتورة بعد التعديل (يحتوي على المعرف Id والأصناف الجديدة والبيانات المحدّثة).</param>
    /// <returns>SaleDto للفاتورة المحدّثة مع اسم العميل وطريقة الدفع. أو رسالة خطأ توضيحية في حال فشل العملية.</returns>
    public async Task<Result<SaleDto>> UpdateAsync(Sale entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<SaleDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                // 1. جلب الفاتورة الأصلية مع الأصناف من قاعدة البيانات
                var originalSale = await db.Sales
                    .Include(s => s.Items)
                    .Include(s => s.PaymentMethod)
                    .FirstOrDefaultAsync(s => s.Id == entity.Id);

                if (originalSale == null)
                    return Result<SaleDto>.Failure("الفاتورة غير موجودة");

                // 2. إرجاع المخزون للحالة السابقة قبل تعديل الكميات
                foreach (var origItem in originalSale.Items)
                {
                    var product = await db.Products.FindAsync(origItem.ProductId);
                    if (product != null)
                    {
                        product.CurrentStock += origItem.Quantity;
                    }

                    if (origItem.ProductBatchId.HasValue)
                    {
                        var batch = await db.ProductBatches.FindAsync(origItem.ProductBatchId.Value);
                        if (batch != null)
                        {
                            batch.Quantity += origItem.Quantity;
                        }
                    }
                }

                // 3. إرجاع ديون العميل الأصلي
                if (originalSale.PaymentMethod?.Name == "آجل" && originalSale.CustomerId.HasValue)
                {
                    var customer = await db.Customers.FindAsync(originalSale.CustomerId.Value);
                    if (customer != null)
                    {
                        customer.TotalDebt -= originalSale.Total;
                    }
                }

                var paymentMethod = await db.PaymentMethods.FindAsync(entity.PaymentMethodId);
                if (paymentMethod == null)
                    return Result<SaleDto>.Failure("طريقة الدفع المحددة غير موجودة");

                // 4. تطبيق ديون العميل الجديد/المعدّل
                if (paymentMethod.Name == "آجل")
                {
                    if (!entity.CustomerId.HasValue)
                        return Result<SaleDto>.Failure("يجب اختيار عميل للمبيعات الآجلة");

                    var customer = await db.Customers.FindAsync(entity.CustomerId.Value);
                    if (customer is null)
                        return Result<SaleDto>.Failure("العميل المحدد غير موجود");

                    // التحقق من حد الائتمان بعد التعديل
                    if (customer.CreditLimit > 0 && (customer.TotalDebt + entity.Total) > customer.CreditLimit)
                    {
                        return Result<SaleDto>.Failure($"لا يمكن إتمام التعديل. رصيد الزبون بعد التعديل ({customer.TotalDebt + entity.Total:N2}) سيتجاوز حد ائتمانه ({customer.CreditLimit:N2})");
                    }

                    customer.TotalDebt += entity.Total;
                    entity.Status = "Debt";
                }
                else
                {
                    entity.Status = "Paid";
                }

                // 5. تطبيق خصم المخزون الجديد بعد التحقق من توفر المواد
                foreach (var item in entity.Items)
                {
                    var product = await db.Products.FindAsync(item.ProductId);
                    if (product is null)
                        return Result<SaleDto>.Failure("أحد المنتجات المحددة غير موجود");

                    if (!product.IsActive)
                        return Result<SaleDto>.Failure($"المنتج '{product.Name}' غير نشط حالياً");

                    if (product.CurrentStock < item.Quantity)
                        return Result<SaleDto>.Failure($"الكمية المطلوبة من الصنف '{product.Name}' غير متوفرة. المتاح حالياً مع التعديل: {product.CurrentStock}");

                    product.CurrentStock -= item.Quantity;

                    // خصم من كميات التشغيلات/البتشات (FIFO)
                    var batches = await db.ProductBatches
                        .Where(b => b.ProductId == product.Id && b.Quantity > 0)
                        .OrderBy(b => b.ExpiryDate)
                        .ThenBy(b => b.ProductionDate)
                        .ToListAsync();

                    if (batches.Count > 0)
                    {
                        decimal remainingQty = item.Quantity;
                        foreach (var batch in batches)
                        {
                            if (remainingQty <= 0) break;

                            if (batch.Quantity >= remainingQty)
                            {
                                batch.Quantity -= remainingQty;
                                item.ProductBatchId = batch.Id;
                                remainingQty = 0;
                            }
                            else
                            {
                                remainingQty -= batch.Quantity;
                                batch.Quantity = 0;
                                item.ProductBatchId = batch.Id;
                            }
                        }
                    }
                }

                // 6. تحديث خصائص الفاتورة الرئيسية
                originalSale.CustomerId = entity.CustomerId;
                originalSale.SaleDate = entity.SaleDate;
                originalSale.SubTotal = entity.SubTotal;
                originalSale.Discount = entity.Discount;
                originalSale.Total = entity.Total;
                originalSale.PaymentMethodId = entity.PaymentMethodId;
                originalSale.Status = entity.Status;

                // 7. إزالة الأصناف القديمة وحفظ الأصناف الجديدة
                db.SaleItems.RemoveRange(originalSale.Items);
                originalSale.Items.Clear();

                foreach (var item in entity.Items)
                {
                    item.SaleId = originalSale.Id;
                    originalSale.Items.Add(item);
                }

                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                string customerName = "عميل نقدي";
                if (originalSale.CustomerId.HasValue)
                {
                    var cust = await db.Customers.FindAsync(originalSale.CustomerId.Value);
                    if (cust != null) customerName = cust.Name;
                }

                return Result<SaleDto>.Success(new SaleDto(
                    originalSale.Id,
                    originalSale.SaleDate,
                    customerName,
                    originalSale.Total,
                    paymentMethod.Name));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ex.ToFailureResult<SaleDto>(_logger);
            }
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<SaleDto>(_logger);
        }
    }

    /// <summary>
    /// حذف فاتورة مبيعات من النظام مع استرجاع جميع التأثيرات السابقة.
    /// تتم العملية ضمن معاملة (Transaction) وتشمل:
    /// 1- جلب الفاتورة كاملة مع الأصناف وطريقة الدفع.
    /// 2- استرجاع المخزون: إرجاع الكميات إلى المخزون الكلي لكل منتج
    ///    وإرجاع الكميات إلى الباتشات (ProductBatch) التي خُصمت منها.
    /// 3- إلغاء ديون العميل: إذا كانت الفاتورة آجلة، يتم خصم قيمة الفاتورة
    ///    من إجمالي دين العميل (TotalDebt).
    /// 4- حذف الفاتورة نهائياً من قاعدة البيانات (بما في ذلك الأصناف المرتبطة
    ///    عبر علاقة الحذف المتتالي Cascade Delete).
    /// 5- حفظ التغييرات وتأكيد المعاملة.
    /// في حال حدوث خطأ في أي خطوة يتم التراجع عن المعاملة بالكامل
    /// لإعادة البيانات إلى حالتها السابقة.
    /// ملاحظة: هذا الحذف نهائي ولا يمكن التراجع عنه بعد الإتمام.
    /// </summary>
    /// <param name="id">معرف فاتورة المبيعات المراد حذفها.</param>
    /// <returns>نتيجة العملية: Success إذا تم حذف الفاتورة واسترجاع المخزون والديون بنجاح. Failure مع رسالة توضيحية في حال وجود خطأ.</returns>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var entity = await db.Sales
                    .Include(s => s.Items)
                    .Include(s => s.PaymentMethod)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (entity is null)
                    return Result.Failure("الفاتورة غير موجودة");

                // 1. استرجاع المخزون للأصناف المحذوفة
                foreach (var item in entity.Items)
                {
                    var product = await db.Products.FindAsync(item.ProductId);
                    if (product != null)
                    {
                        product.CurrentStock += item.Quantity;
                    }

                    if (item.ProductBatchId.HasValue)
                    {
                        var batch = await db.ProductBatches.FindAsync(item.ProductBatchId.Value);
                        if (batch != null)
                        {
                            batch.Quantity += item.Quantity;
                        }
                    }
                }

                // 2. إلغاء ديون العميل للفاتورة الآجلة
                if (entity.PaymentMethod?.Name == "آجل" && entity.CustomerId.HasValue)
                {
                    var customer = await db.Customers.FindAsync(entity.CustomerId.Value);
                    if (customer != null)
                    {
                        customer.TotalDebt -= entity.Total;
                    }
                }

                // 3. حذف الفاتورة
                db.Sales.Remove(entity);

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
}
