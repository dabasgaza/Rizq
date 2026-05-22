using Domain.Models;

namespace Service.Validation;

public class SupplierValidator : ValidatorBase<Supplier>
{
    protected override void ValidateEntity(Supplier entity)
    {
        NotNull(entity.Name, "اسم المورد");
        NotNull(entity.Phone, "رقم الهاتف");
    }
}
