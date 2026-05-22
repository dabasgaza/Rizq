using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;

namespace Service.Services;

/// <summary>خدمة الفئات — تستخدم لعرض الفئات في قائمة اختيار المنتج</summary>
public class CategoryService(IDbContextFactory factory) : ICategoryService
{
    /// <summary>جلب كل الفئات مرتبة أبجدياً</summary>
    public async Task<Result<List<Domain.Models.Category>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var categories = await db.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();
            return Result<List<Category>>.Success(categories);
        }
        catch (Exception ex)
        {
            return Result<List<Category>>.Failure(ex.Message);
        }
    }

    /// <summary>إضافة فئة جديدة</summary>
    public async Task<Result<Category>> CreateAsync(Category category)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(category.Name))
            {
                return Result<Category>.Failure("اسم الفئة مطلوب");
            }

            using var db = factory.Create();
            var exists = await db.Categories
                .AnyAsync(c => c.Name.ToLower() == category.Name.Trim().ToLower());

            if (exists)
            {
                return Result<Category>.Failure("هذه الفئة موجودة بالفعل");
            }

            category.Name = category.Name.Trim();
            category.Description ??= "";
            db.Categories.Add(category);
            await db.SaveChangesAsync();

            return Result<Category>.Success(category);
        }
        catch (Exception ex)
        {
            return Result<Category>.Failure(ex.Message);
        }
    }
}