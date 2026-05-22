using Domain.Models;

namespace Service.Validation;

public class SaleValidator : ValidatorBase<Sale>
{
    protected override void ValidateEntity(Sale entity)
    {
        Positive(entity.Total, "الإجمالي");
        NotNull(entity.PaymentMethod, "طريقة الدفع");
    }
}
