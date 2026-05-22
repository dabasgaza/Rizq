using Service.Common;

namespace Service.Interfaces;

/// <summary>خدمة الفئات — جلب الفئات لعرضها في قوائم الاختيار</summary>
public interface ICategoryService
{
    /// <summary>جلب كل الفئات (لاختيار فئة المنتج)</summary>
    Task<Result<List<Domain.Models.Category>>> GetAllAsync();

    /// <summary>إضافة فئة جديدة</summary>
    Task<Result<Domain.Models.Category>> CreateAsync(Domain.Models.Category category);
}