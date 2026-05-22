using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

public class SupplierService(IDbContextFactory factory, IValidator<Supplier> validator) : ISupplierService
{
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
            return Result<List<SupplierDto>>.Failure(ex.Message);
        }
    }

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
            return Result<SupplierDto?>.Failure(ex.Message);
        }
    }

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
            return Result<Supplier?>.Failure(ex.Message);
        }
    }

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
            return Result<SupplierDto>.Failure(ex.Message);
        }
    }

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
            return Result<SupplierDto>.Failure(ex.Message);
        }
    }

    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Suppliers.FindAsync(id);
            if (entity is null)
                return Result.Failure("المورد غير موجود");

            if (await db.PurchaseOrders.AnyAsync(po => po.SupplierId == id))
                return Result.Failure("لا يمكن حذف المورد لأنه لديه فواتير شراء مسجلة");

            db.Suppliers.Remove(entity);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}
