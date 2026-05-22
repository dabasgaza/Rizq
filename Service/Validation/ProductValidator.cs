using Domain.Models;

namespace Service.Validation;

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
