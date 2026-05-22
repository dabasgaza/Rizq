using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

public class ExpenseService(IDbContextFactory factory, IValidator<Expense> validator) : IExpenseService
{
    public async Task<Result<List<ExpenseDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var expenses = await db.Expenses
                .Select(e => new ExpenseDto(
                    e.Id,
                    e.Date,
                    e.Category,
                    e.Description,
                    e.Amount
                ))
                .ToListAsync();
            return Result<List<ExpenseDto>>.Success(expenses);
        }
        catch (Exception ex)
        {
            return Result<List<ExpenseDto>>.Failure(ex.Message);
        }
    }

    public async Task<Result<ExpenseDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var expense = await db.Expenses
                .Where(e => e.Id == id)
                .Select(e => new ExpenseDto(
                    e.Id,
                    e.Date,
                    e.Category,
                    e.Description,
                    e.Amount
                ))
                .FirstOrDefaultAsync();
            return Result<ExpenseDto?>.Success(expense);
        }
        catch (Exception ex)
        {
            return Result<ExpenseDto?>.Failure(ex.Message);
        }
    }

    /// <summary>جلب كيان المصروف كاملاً للتعديل عبر الـ Dialog Binding</summary>
    public async Task<Result<Expense?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Expenses.FindAsync(id);
            return Result<Expense?>.Success(entity);
        }
        catch (Exception ex)
        {
            return Result<Expense?>.Failure(ex.Message);
        }
    }

    /// <summary>إضافة مصروف جديد بعد التحقق من الصحة</summary>
    public async Task<Result<ExpenseDto>> CreateAsync(Expense entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ExpenseDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Expenses.Add(entity);
            await db.SaveChangesAsync();

            return Result<ExpenseDto>.Success(new ExpenseDto(
                entity.Id, entity.Date, entity.Category, entity.Description, entity.Amount));
        }
        catch (Exception ex)
        {
            return Result<ExpenseDto>.Failure(ex.Message);
        }
    }

    /// <summary>تحديث بيانات مصروف</summary>
    public async Task<Result<ExpenseDto>> UpdateAsync(Expense entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<ExpenseDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Expenses.Update(entity);
            await db.SaveChangesAsync();

            return Result<ExpenseDto>.Success(new ExpenseDto(
                entity.Id, entity.Date, entity.Category, entity.Description, entity.Amount));
        }
        catch (Exception ex)
        {
            return Result<ExpenseDto>.Failure(ex.Message);
        }
    }

    /// <summary>حذف مصروف</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Expenses.FindAsync(id);
            if (entity is null)
                return Result.Failure("المصروف غير موجود");

            db.Expenses.Remove(entity);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}