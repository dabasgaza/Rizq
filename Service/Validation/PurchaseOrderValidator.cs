using Domain.Models;

namespace Service.Validation;

/// <summary>
/// أداة تحقق من صحة كيان فاتورة الشراء. تتحقق من وجود مورد صالح،
/// ومن وجود صنف واحد على الأقل، ومن صحة بيانات كل صنف (المنتج، الكمية، السعر).
/// </summary>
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

        if (entity.PaymentStatus == "Partial")
        {
            if (entity.PaidAmount <= 0)
                AddError("المبلغ المدفوع للدفع الجزئي يجب أن يكون أكبر من صفر");
            if (entity.PaidAmount >= entity.Total)
                AddError("المبلغ المدفوع للدفع الجزئي يجب أن يكون أقل من إجمالي الفاتورة");
        }
        else if (entity.PaymentStatus == "Paid")
        {
            if (entity.PaidAmount != entity.Total)
                AddError("المبلغ المدفوع للفاتورة المدفوعة يجب أن يساوي إجمالي الفاتورة");
        }
        else if (entity.PaymentStatus == "Unpaid")
        {
            if (entity.PaidAmount != 0)
                AddError("المبلغ المدفوع للفاتورة غير المدفوعة يجب أن يكون صفراً");
        }
    }
}
