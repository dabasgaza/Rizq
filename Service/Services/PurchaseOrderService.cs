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
/// خدمة أوامر الشراء — المسؤولة عن إدارة دورة حياة فواتير شراء المنتجات من الموردين.
/// فواتير الشراء تُستخدم لتوثيق عملية شراء المنتجات وتغذية المخزون.
/// مسؤوليات الخدمة:
/// 1- إنشاء فاتورة شراء جديدة ضمن معاملة (Transaction) واحدة تشمل:
///    a- التحقق من وجود المورد وتحديث رصيده في الفواتير غير المدفوعة.
///    b- زيادة المخزون لكل منتج تم شراؤه.
///    c- إنشاء باتشات/تشغيلات (ProductBatch) جديدة مع تواريخ الإنتاج والصلاحية.
/// 2- جلب فواتير الشراء للعرض (بصيغة DTO أو Entity مع العلاقات).
/// 3- ملاحظة: التعديل والحذف غير مدعومين حالياً لهذه الخدمة.
/// جميع عمليات الإنشاء تتم ضمن Transaction لضمان التكامل — إما تنجح كل العمليات
/// أو تعود البيانات إلى حالتها الأصلية.
/// </summary>
public class PurchaseOrderService(IDbContextFactory factory, IValidator<PurchaseOrder> validator, ILogger<PurchaseOrderService> logger) : IPurchaseOrderService
{
    private readonly ILogger<PurchaseOrderService> _logger = logger;

    /// <summary>
    /// جلب جميع فواتير الشراء من قاعدة البيانات وتحويلها إلى PurchaseOrderDto.
    /// تقوم الدالة باستعلام جميع سجلات فواتير الشراء وتحويل كل فاتورة إلى DTO
    /// يحتوي على: المعرف، معرف المورد، اسم المورد، تاريخ الفاتورة، الإجمالي،
    /// المبلغ المدفوع، وحالة الدفع.
    /// إذا كان المورد غير معروف (محذوف أو null) يُعرض اسم "مورد غير معروف".
    /// تُستخدم هذه الدالة في شاشة قائمة فواتير الشراء الأساسية.
    /// </summary>
    /// <returns>قائمة PurchaseOrderDto تحتوي على جميع فواتير الشراء مع اسم المورد وحالة الدفع.</returns>
    public async Task<Result<List<PurchaseOrderDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var pos = await db.PurchaseOrders
                .Select(p => new PurchaseOrderDto(
                    p.Id,
                    p.SupplierId,
                    p.Supplier == null ? "مورد غير معروف" : p.Supplier.Name,
                    p.OrderDate,
                    p.Total,
                    p.PaidAmount,
                    p.PaymentStatus
                ))
                .ToListAsync();
            return Result<List<PurchaseOrderDto>>.Success(pos);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<List<PurchaseOrderDto>>(_logger);
        }
    }

    /// <summary>
    /// جلب فاتورة شراء محددة عن طريق معرفها وإعادتها بصيغة PurchaseOrderDto.
    /// تُستخدم عندما يختار المستخدم فاتورة معينة من القائمة لعرض تفاصيلها.
    /// إذا لم تُعثر فاتورة بهذا المعرف تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف فاتورة الشراء (رقم فريد) المراد البحث عنها.</param>
    /// <returns>كائن PurchaseOrderDto إذا وُجدت الفاتورة، أو null إذا لم تُعثر. أو رسالة خطأ.</returns>
    public async Task<Result<PurchaseOrderDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var po = await db.PurchaseOrders
                .Where(p => p.Id == id)
                .Select(p => new PurchaseOrderDto(
                    p.Id,
                    p.SupplierId,
                    p.Supplier == null ? "مورد غير معروف" : p.Supplier.Name,
                    p.OrderDate,
                    p.Total,
                    p.PaidAmount,
                    p.PaymentStatus
                ))
                .FirstOrDefaultAsync();
            return Result<PurchaseOrderDto?>.Success(po);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<PurchaseOrderDto?>(_logger);
        }
    }

    /// <summary>
    /// جلب كيان فاتورة الشراء الكامل مع جميع العلاقات المرتبطة بها.
    /// تقوم الدالة بتحميل الكيان مع:
    /// - المورد (Supplier) عبر Include.
    /// - أصناف الفاتورة (Items) مع المنتج المرتبط (Product) عبر ThenInclude.
    /// - أصناف الفاتورة مع الباتش/التشغيلة (ProductBatch) عبر ThenInclude.
    /// يُستخدم هذا التحميل الكامل في:
    /// - شاشة عرض تفاصيل الفاتورة.
    /// - طباعة الفاتورة.
    /// - العمليات التي تحتاج بيانات المورد والمنتجات والباتشات معاً.
    /// إذا لم تُعثر الفاتورة تُعاد قيمة null.
    /// </summary>
    /// <param name="id">معرف فاتورة الشراء (رقم فريد).</param>
    /// <returns>كيان PurchaseOrder الكامل مع المورد والأصناف والمنتجات والباتشات. أو null إذا لم تُعثر. أو رسالة خطأ.</returns>
    public async Task<Result<PurchaseOrder?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.PurchaseOrders
                .Include(p => p.Supplier)
                .Include(p => p.Items)
                    .ThenInclude(i => i.Product)
                .Include(p => p.Items)
                    .ThenInclude(i => i.ProductBatch)
                .FirstOrDefaultAsync(p => p.Id == id);
            return Result<PurchaseOrder?>.Success(entity);
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<PurchaseOrder?>(_logger);
        }
    }

    /// <summary>
    /// إنشاء فاتورة شراء جديدة في النظام — وهي العملية الرئيسية لهذه الخدمة.
    /// تتم العملية ضمن معاملة قاعدة بيانات (Transaction) واحدة لضمان التكامل.
    /// الخطوات التفصيلية:
    /// 1- التحقق من صحة بيانات الفاتورة عبر Validator.
    /// 2- تعيين تاريخ الفاتورة (إذا لم يُحدد تاريخ، يُستخدم تاريخ اليوم).
    /// 3- بدء معاملة قاعدة بيانات.
    /// 4- التحقق من وجود المورد — إذا لم يُوجد تُعاد رسالة خطأ.
    /// 5- إذا كانت حالة الدفع غير "مدفوع" (Paid)، يتم زيادة رصيد المورد
    ///    بقيمة الفاتورة (لأن الفاتورة أصبحت ديناً على المنشأة للمورد).
    /// 6- لكل صنف في الفاتورة:
    ///    a- التحقق من وجود المنتج وأنه نشط (IsActive).
    ///    b- زيادة كمية المخزون الكلية للمنتج (CurrentStock).
    ///    c- إنشاء باتش/تشغيلة جديدة (ProductBatch) مع:
    ///       - رقم الباتش (يولّد تلقائياً إذا لم يُحدد).
    ///       - تاريخ الإنتاج (اليوم إذا لم يُحدد).
    ///       - تاريخ الصلاحية (اختياري).
    ///       - الكمية وسعر التكلفة.
    ///    d- ربط الباتش بالصنف في الفاتورة.
    /// 7- إضافة الفاتورة إلى قاعدة البيانات وحفظ التغييرات.
    /// 8- تأكيد المعاملة (Commit).
    /// في حال حدوث خطأ في أي خطوة (مثل منتج غير موجود أو غير نشط)،
    /// يتم التراجع عن المعاملة (Rollback) وإعادة كل شيء كما كان.
    /// </summary>
    /// <param name="entity">كيان فاتورة الشراء مع الأصناف (Items) المراد شراؤها. كل صنف يحتوي على المنتج والكمية وسعر الوحدة وتاريخ الصلاحية.</param>
    /// <returns>PurchaseOrderDto للفاتورة المُنشأة مع المعرف الجديد واسم المورد وحالة الدفع. أو رسالة خطأ توضيحية.</returns>
    public async Task<Result<PurchaseOrderDto>> CreateAsync(PurchaseOrder entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<PurchaseOrderDto>.Failure(validation.Error!);

        try
        {
            entity.OrderDate = entity.OrderDate == default ? DateTime.Now : entity.OrderDate;

            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                // 1. تحقق من المورد وتحديث الرصيد
                var supplier = await db.Suppliers.FindAsync(entity.SupplierId);
                if (supplier is null)
                    return Result<PurchaseOrderDto>.Failure("المورد المحدد غير موجود");

                if (entity.PaymentStatus == "Paid")
                {
                    entity.PaidAmount = entity.Total;
                }
                else if (entity.PaymentStatus == "Unpaid")
                {
                    entity.PaidAmount = 0;
                }

                supplier.Balance += (entity.Total - entity.PaidAmount);

                // 2. تحديث المخزون وإنشاء الباتشات لكل صنف في الفاتورة
                foreach (var item in entity.Items)
                {
                    var product = await db.Products.FindAsync(item.ProductId);
                    if (product is null)
                        return Result<PurchaseOrderDto>.Failure("أحد المنتجات المحددة غير موجود");

                    if (!product.IsActive)
                        return Result<PurchaseOrderDto>.Failure($"المنتج '{product.Name}' غير نشط حالياً");

                    // زيادة كمية المخزون الكلية للمنتج
                    product.CurrentStock += item.Quantity;

                    // إنشاء تشغيلة (Batch) جديدة وتعيينها للصنف
                    var batch = new ProductBatch
                    {
                        ProductId = item.ProductId,
                        BatchNo = string.IsNullOrWhiteSpace(item.BatchNo) ? $"PO-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpper()}" : item.BatchNo,
                        ProductionDate = item.ProductionDate == default ? DateTime.Now : item.ProductionDate,
                        ExpiryDate = item.ExpiryDate,
                        Quantity = item.Quantity,
                        CostPrice = item.UnitPrice
                    };

                    db.ProductBatches.Add(batch);
                    item.ProductBatch = batch;

                    // تفريغ الكيانات المرتبطة لتجنب مشاكل التتبع في EF Core
                    item.Product = null!;
                    item.PurchaseOrder = null!;
                }

                db.PurchaseOrders.Add(entity);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Result<PurchaseOrderDto>.Success(new PurchaseOrderDto(
                    entity.Id,
                    entity.SupplierId,
                    supplier.Name,
                    entity.OrderDate,
                    entity.Total,
                    entity.PaidAmount,
                    entity.PaymentStatus
                ));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ex.ToFailureResult<PurchaseOrderDto>(_logger);
            }
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<PurchaseOrderDto>(_logger);
        }
    }

    /// <summary>
    /// تحديث بيانات فاتورة شراء موجودة وإعادة حساب المخزون ورصيد المورد.
    /// </summary>
    public async Task<Result<PurchaseOrderDto>> UpdateAsync(PurchaseOrder entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<PurchaseOrderDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                // 1. جلب الفاتورة الأصلية مع الأصناف والباتشات
                var originalOrder = await db.PurchaseOrders
                    .Include(po => po.Items)
                        .ThenInclude(i => i.ProductBatch)
                    .Include(po => po.Supplier)
                    .FirstOrDefaultAsync(po => po.Id == entity.Id);

                if (originalOrder == null)
                    return Result<PurchaseOrderDto>.Failure("فاتورة الشراء غير موجودة");

                // 2. تحديد الأصناف المحذوفة وتراجع تأثيرها
                var newItemsIds = entity.Items.Select(i => i.Id).Where(id => id > 0).ToList();
                var deletedItems = originalOrder.Items.Where(oi => !newItemsIds.Contains(oi.Id)).ToList();

                foreach (var origItem in deletedItems)
                {
                    // التحقق مما إذا كان الباتش قد تم البيع منه
                    if (origItem.ProductBatchId.HasValue)
                    {
                        var isUsedInSales = await db.SaleItems.AnyAsync(si => si.ProductBatchId == origItem.ProductBatchId.Value);
                        if (isUsedInSales)
                        {
                            var product = await db.Products.FindAsync(origItem.ProductId);
                            return Result<PurchaseOrderDto>.Failure($"لا يمكن حذف المنتج '{product?.Name ?? "غير معروف"}' من الفاتورة لأنه تم البيع من هذه التشغيلة بالفعل.");
                        }
                    }

                    // تراجع كمية المخزون
                    var productEntity = await db.Products.FindAsync(origItem.ProductId);
                    if (productEntity != null)
                    {
                        productEntity.CurrentStock -= origItem.Quantity;
                    }

                    // حذف الباتش
                    if (origItem.ProductBatch != null)
                    {
                        db.ProductBatches.Remove(origItem.ProductBatch);
                    }

                    // حذف صنف الفاتورة
                    db.PurchaseOrderItems.Remove(origItem);
                }

                // 3. تعديل رصيد المورد للحالة السابقة (Undo)
                if (originalOrder.Supplier != null)
                {
                    originalOrder.Supplier.Balance -= (originalOrder.Total - originalOrder.PaidAmount);
                }

                // 4. معالجة الأصناف المتبقية والمضافة حديثاً
                foreach (var item in entity.Items)
                {
                    var product = await db.Products.FindAsync(item.ProductId);
                    if (product is null)
                        return Result<PurchaseOrderDto>.Failure("أحد المنتجات المحددة غير موجود");

                    if (!product.IsActive)
                        return Result<PurchaseOrderDto>.Failure($"المنتج '{product.Name}' غير نشط حالياً");

                    if (item.Id > 0)
                    {
                        // صنف موجود بالفعل — نقوم بتحديثه والباتش المرتبط به
                        var origItem = originalOrder.Items.FirstOrDefault(oi => oi.Id == item.Id);
                        if (origItem != null)
                        {
                            // التحقق من المبيعات
                            if (origItem.ProductBatchId.HasValue)
                            {
                                var isUsedInSales = await db.SaleItems.AnyAsync(si => si.ProductBatchId == origItem.ProductBatchId.Value);
                                if (isUsedInSales)
                                {
                                    if (origItem.ProductId != item.ProductId)
                                    {
                                        return Result<PurchaseOrderDto>.Failure($"لا يمكن تغيير المنتج '{product.Name}' في هذا السطر لأنه تم البيع منه بالفعل.");
                                    }

                                    var soldQuantity = await db.SaleItems
                                        .Where(si => si.ProductBatchId == origItem.ProductBatchId.Value)
                                        .SumAsync(si => (decimal?)si.Quantity) ?? 0;

                                    if (item.Quantity < soldQuantity)
                                    {
                                        return Result<PurchaseOrderDto>.Failure($"لا يمكن تقليل كمية المنتج '{product.Name}' إلى أقل من الكمية المباعة بالفعل ({soldQuantity}).");
                                    }
                                }
                            }

                            // تعديل المخزون
                            if (origItem.ProductId != item.ProductId)
                            {
                                var oldProduct = await db.Products.FindAsync(origItem.ProductId);
                                if (oldProduct != null)
                                {
                                    oldProduct.CurrentStock -= origItem.Quantity;
                                }
                                product.CurrentStock += item.Quantity;
                            }
                            else
                            {
                                product.CurrentStock += (item.Quantity - origItem.Quantity);
                            }

                            // تحديث الباتش
                            if (origItem.ProductBatch != null)
                            {
                                origItem.ProductBatch.ProductId = item.ProductId;
                                origItem.ProductBatch.BatchNo = string.IsNullOrWhiteSpace(item.BatchNo) ? origItem.ProductBatch.BatchNo : item.BatchNo;
                                origItem.ProductBatch.ProductionDate = item.ProductionDate;
                                origItem.ProductBatch.ExpiryDate = item.ExpiryDate;
                                origItem.ProductBatch.Quantity = item.Quantity;
                                origItem.ProductBatch.CostPrice = item.UnitPrice;
                            }

                            // تحديث صنف الفاتورة
                            origItem.ProductId = item.ProductId;
                            origItem.Quantity = item.Quantity;
                            origItem.UnitPrice = item.UnitPrice;
                            origItem.BatchNo = item.BatchNo;
                            origItem.ProductionDate = item.ProductionDate;
                            origItem.ExpiryDate = item.ExpiryDate;
                        }
                    }
                    else
                    {
                        // صنف جديد كلياً مضاف للفاتورة
                        product.CurrentStock += item.Quantity;

                        var batch = new ProductBatch
                        {
                            ProductId = item.ProductId,
                            BatchNo = string.IsNullOrWhiteSpace(item.BatchNo) ? $"PO-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..4].ToUpper()}" : item.BatchNo,
                            ProductionDate = item.ProductionDate == default ? DateTime.Now : item.ProductionDate,
                            ExpiryDate = item.ExpiryDate,
                            Quantity = item.Quantity,
                            CostPrice = item.UnitPrice
                        };

                        db.ProductBatches.Add(batch);

                        var newItem = new PurchaseOrderItem
                        {
                            PurchaseOrderId = originalOrder.Id,
                            ProductId = item.ProductId,
                            Quantity = item.Quantity,
                            UnitPrice = item.UnitPrice,
                            ProductBatch = batch,
                            BatchNo = item.BatchNo,
                            ProductionDate = item.ProductionDate,
                            ExpiryDate = item.ExpiryDate
                        };

                        db.PurchaseOrderItems.Add(newItem);
                    }
                }

                // 5. تحديث خصائص الفاتورة ورصيد المورد
                var supplier = await db.Suppliers.FindAsync(entity.SupplierId);
                if (supplier is null)
                    return Result<PurchaseOrderDto>.Failure("المورد المحدد غير موجود");

                if (entity.PaymentStatus == "Paid")
                {
                    entity.PaidAmount = entity.Total;
                }
                else if (entity.PaymentStatus == "Unpaid")
                {
                    entity.PaidAmount = 0;
                }

                supplier.Balance += (entity.Total - entity.PaidAmount);

                originalOrder.SupplierId = entity.SupplierId;
                originalOrder.OrderDate = entity.OrderDate;
                originalOrder.Total = entity.Total;
                originalOrder.PaidAmount = entity.PaidAmount;
                originalOrder.PaymentStatus = entity.PaymentStatus;

                // تفريغ الكيانات لـ EF Core
                foreach (var dbItem in originalOrder.Items)
                {
                    dbItem.Product = null!;
                    dbItem.PurchaseOrder = null!;
                }
                foreach (var entry in db.ChangeTracker.Entries<PurchaseOrderItem>())
                {
                    entry.Entity.Product = null!;
                    entry.Entity.PurchaseOrder = null!;
                }

                await db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Result<PurchaseOrderDto>.Success(new PurchaseOrderDto(
                    originalOrder.Id,
                    originalOrder.SupplierId,
                    supplier.Name,
                    originalOrder.OrderDate,
                    originalOrder.Total,
                    originalOrder.PaidAmount,
                    originalOrder.PaymentStatus
                ));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ex.ToFailureResult<PurchaseOrderDto>(_logger);
            }
        }
        catch (Exception ex)
        {
            return ex.ToFailureResult<PurchaseOrderDto>(_logger);
        }
    }

    /// <summary>
    /// حذف فاتورة شراء وتحديث المخزون ورصيد المورد.
    /// </summary>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var entity = await db.PurchaseOrders
                    .Include(po => po.Items)
                        .ThenInclude(i => i.ProductBatch)
                    .Include(po => po.Supplier)
                    .FirstOrDefaultAsync(po => po.Id == id);

                if (entity is null)
                    return Result.Failure("فاتورة الشراء غير موجودة");

                // 1. التحقق من المبيعات واسترجاع المخزون والباتشات
                foreach (var item in entity.Items)
                {
                    if (item.ProductBatchId.HasValue)
                    {
                        var isUsedInSales = await db.SaleItems.AnyAsync(si => si.ProductBatchId == item.ProductBatchId.Value);
                        if (isUsedInSales)
                        {
                            var product = await db.Products.FindAsync(item.ProductId);
                            return Result.Failure($"لا يمكن حذف فاتورة الشراء لأن المنتج '{product?.Name ?? "غير معروف"}' تم البيع من هذه التشغيلة بالفعل.");
                        }
                    }

                    var productEntity = await db.Products.FindAsync(item.ProductId);
                    if (productEntity != null)
                    {
                        productEntity.CurrentStock -= item.Quantity;
                    }

                    if (item.ProductBatch != null)
                    {
                        db.ProductBatches.Remove(item.ProductBatch);
                    }
                }

                // 2. تعديل رصيد المورد
                if (entity.Supplier != null)
                {
                    entity.Supplier.Balance -= (entity.Total - entity.PaidAmount);
                }

                // 3. حذف الفاتورة (حذف متتالي للأصناف)
                db.PurchaseOrders.Remove(entity);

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
