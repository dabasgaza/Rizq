using Domain.Models;

namespace Service.Validation;

/// <summary>
/// أداة تحقق من صحة كيان فاتورة البيع. تتحقق من أن الإجمالي قيمة موجبة
/// وأن طريقة الدفع محددة.
/// </summary>
public class SaleValidator : ValidatorBase<Sale>
{
    protected override void ValidateEntity(Sale entity)
    {
        Positive(entity.Total, "الإجمالي");
        if (entity.PaymentMethodId <= 0)
            AddError("طريقة الدفع مطلوبة");
    }
}
