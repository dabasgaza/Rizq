using Domain.Models;

namespace Service.Validation;

/// <summary>
/// أداة تحقق من صحة كيان المورد. تتحقق من أن اسم المورد ورقم الهاتف والعنوان غير فارغة.
/// </summary>
public class SupplierValidator : ValidatorBase<Supplier>
{
    protected override void ValidateEntity(Supplier entity)
    {
        NotNull(entity.Name, "اسم المورد");
        NotNull(entity.Phone, "رقم الهاتف");
        NotNull(entity.Address, "العنوان");
    }
}
