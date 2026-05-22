using Domain.Models;

namespace Service.Validation;

public class PurchaseOrderValidator : ValidatorBase<PurchaseOrder>
{
    protected override void ValidateEntity(PurchaseOrder entity)
    {
        if (entity.SupplierId <= 0)
            AddError("يجب اختيار المورد");

        if (entity.Items == null || !entity.Items.Any())
        {
            AddError("يجب إضافة صنف واحد على الأقل في فاتورة الشراء");
            return;
        }

        foreach (var item in entity.Items)
        {
            if (item.ProductId <= 0)
                AddError("يرجى تحديد المنتج لكل الأصناف");
            
            if (item.Quantity <= 0)
                AddError("الكمية يجب أن تكون أكبر من صفر للمنتجات المحددة");

            if (item.UnitPrice < 0)
                AddError("سعر الشراء يجب أن يكون قيمة موجبة أو صفر");
        }
    }
}
