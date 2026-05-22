using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

public class SaleService(IDbContextFactory factory, IValidator<Sale> validator) : ISaleService
{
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
                    s.PaymentMethod
                ))
                .ToListAsync();
            return Result<List<SaleDto>>.Success(sales);
        }
        catch (Exception ex)
        {
            return Result<List<SaleDto>>.Failure(ex.Message);
        }
    }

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
                    s.PaymentMethod
                ))
                .FirstOrDefaultAsync();
            return Result<SaleDto?>.Success(sale);
        }
        catch (Exception ex)
        {
            return Result<SaleDto?>.Failure(ex.Message);
        }
    }

    /// <summary>إضافة فاتورة بيع جديدة مع الأصناف وتحديث المخزون والديون</summary>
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
                if (entity.PaymentMethod == "آجل")
                {
                    if (!entity.CustomerId.HasValue)
                        return Result<SaleDto>.Failure("يجب اختيار عميل للمبيعات الآجلة");

                    var customer = await db.Customers.FindAsync(entity.CustomerId.Value);
                    if (customer is null)
                        return Result<SaleDto>.Failure("العميل المحدد غير موجود");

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

                    if (product.CurrentStock < item.Quantity)
                        return Result<SaleDto>.Failure($"الكمية المطلوبة من الصنف '{product.Name}' غير متوفرة. المتاح: {product.CurrentStock}");

                    // خصم من المخزون الكلي للمنتج
                    product.CurrentStock -= item.Quantity;

                    // خصم من كميات التشغيلات/البتشات (FIFO) إن وجدت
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
                    entity.PaymentMethod));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Result<SaleDto>.Failure(ex.Message);
            }
        }
        catch (Exception ex)
        {
            return Result<SaleDto>.Failure(ex.Message);
        }
    }

    /// <summary>جلب كيان الفاتورة كاملاً للتعديل أو الطباعة</summary>
    public async Task<Result<Sale?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Sales
                .Include(s => s.Customer)
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);
            return Result<Sale?>.Success(entity);
        }
        catch (Exception ex)
        {
            return Result<Sale?>.Failure(ex.Message);
        }
    }
}