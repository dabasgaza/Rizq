using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

public class ProductService(IDbContextFactory factory, IValidator<Product> validator) : IProductService
{
    public async Task<Result<List<ProductDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var products = await db.Products
                .Where(p => p.IsActive)
                .Select(p => new ProductDto(
                    p.Id,
                    p.Name,
                    p.Barcode,
                    p.Category.Name,
                    p.CurrentStock,
                    p.SellPrice,
                    p.CostPrice
                ))
                .ToListAsync();
            return Result<List<ProductDto>>.Success(products);
        }
        catch (Exception ex)
        {
            return Result<List<ProductDto>>.Failure(ex.Message);
        }
    }

    public async Task<Result<ProductDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var product = await db.Products
                .Where(p => p.Id == id)
                .Select(p => new ProductDto(
                    p.Id,
                    p.Name,
                    p.Barcode,
                    p.Category.Name,
                    p.CurrentStock,
                    p.SellPrice,
                    p.CostPrice
                ))
                .FirstOrDefaultAsync();
            return Result<ProductDto?>.Success(product);
        }
        catch (Exception ex)
        {
            return Result<ProductDto?>.Failure(ex.Message);
        }
    }

    /// <summary>جلب كيان المنتج كاملاً للتعديل عبر الـ Dialog Binding</summary>
    public async Task<Result<Product?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Products.FindAsync(id);
            return Result<Product?>.Success(entity);
        }
        catch (Exception ex)
        {
            return Result<Product?>.Failure(ex.Message);
        }
    }

    /// <summary>إضافة منتج جديد بعد التحقق من الصحة</summary>
    public async Task<Result<ProductDto>> CreateAsync(Product entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ProductDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Products.Add(entity);
            await db.SaveChangesAsync();

            return Result<ProductDto>.Success(new ProductDto(
                entity.Id, entity.Name, entity.Barcode,
                entity.Category?.Name ?? "", entity.CurrentStock, entity.SellPrice, entity.CostPrice));
        }
        catch (Exception ex)
        {
            return Result<ProductDto>.Failure(ex.Message);
        }
    }

    /// <summary>تحديث بيانات منتج</summary>
    public async Task<Result<ProductDto>> UpdateAsync(Product entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ProductDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Products.Update(entity);
            await db.SaveChangesAsync();

            return Result<ProductDto>.Success(new ProductDto(
                entity.Id, entity.Name, entity.Barcode,
                entity.Category?.Name ?? "", entity.CurrentStock, entity.SellPrice, entity.CostPrice));
        }
        catch (Exception ex)
        {
            return Result<ProductDto>.Failure(ex.Message);
        }
    }

    /// <summary>حذف منتج (تعطيل — IsActive = false بدلاً من الحذف الفعلي)</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Products.FindAsync(id);
            if (entity is null)
                return Result.Failure("المنتج غير موجود");

            if (await db.SaleItems.AnyAsync(si => si.ProductId == id))
                return Result.Failure("لا يمكن حذف المنتج لأنه موجود في فواتير مبيعات");

            entity.IsActive = false;
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}