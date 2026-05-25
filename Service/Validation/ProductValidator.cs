using Domain.Models;

namespace Service.Validation;

/// <summary>
/// أداة تحقق من صحة كيان المنتج. تتحقق من أن اسم المنتج والباركود غير فارغين،
/// وأن سعر البيع وسعر التكلفة قيم موجبة.
/// </summary>
public class ProductValidator : ValidatorBase<Product>
{
    protected override void ValidateEntity(Product entity)
    {
        NotNull(entity.Name, "اسم المنتج");
        NotNull(entity.Barcode, "الباركود");
        Positive(entity.SellPrice, "سعر البيع");
        Positive(entity.CostPrice, "سعر التكلفة");
    }
}
