using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

public class PurchaseOrderService(IDbContextFactory factory, IValidator<PurchaseOrder> validator) : IPurchaseOrderService
{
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
                    p.IsPaid
                ))
                .ToListAsync();
            return Result<List<PurchaseOrderDto>>.Success(pos);
        }
        catch (Exception ex)
        {
            return Result<List<PurchaseOrderDto>>.Failure(ex.Message);
        }
    }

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
                    p.IsPaid
                ))
                .FirstOrDefaultAsync();
            return Result<PurchaseOrderDto?>.Success(po);
        }
        catch (Exception ex)
        {
            return Result<PurchaseOrderDto?>.Failure(ex.Message);
        }
    }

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
            return Result<PurchaseOrder?>.Failure(ex.Message);
        }
    }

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
                // 1. تحقق من المورد وتحديث الرصيد إذا كان غير مدفوع (آجل)
                var supplier = await db.Suppliers.FindAsync(entity.SupplierId);
                if (supplier is null)
                    return Result<PurchaseOrderDto>.Failure("المورد المحدد غير موجود");

                if (!entity.IsPaid)
                {
                    supplier.Balance += entity.Total;
                }

                // 2. تحديث المخزون وإنشاء الباتشات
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
                    entity.IsPaid
                ));
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Result<PurchaseOrderDto>.Failure(ex.Message);
            }
        }
        catch (Exception ex)
        {
            return Result<PurchaseOrderDto>.Failure(ex.Message);
        }
    }
}
