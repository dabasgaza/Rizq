using Domain.Models;

namespace Service.Validation;

/// <summary>
/// أداة تحقق من صحة كيان العميل. تتحقق من أن اسم العميل ورقم الهاتف والعنوان
/// غير فارغة، وأن حد الائتمان قيمة موجبة.
/// </summary>
public class CustomerValidator : ValidatorBase<Customer>
{
    protected override void ValidateEntity(Customer entity)
    {
        NotNull(entity.Name, "اسم العميل");
        NotNull(entity.Phone, "رقم الهاتف");
        NotNull(entity.Address, "العنوان");
        Positive(entity.CreditLimit, "حد الائتمان");
    }
}
