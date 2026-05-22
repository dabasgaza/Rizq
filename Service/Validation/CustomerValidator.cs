using Domain.Models;

namespace Service.Validation;

public class CustomerValidator : ValidatorBase<Customer>
{
    protected override void ValidateEntity(Customer entity)
    {
        NotNull(entity.Name, "اسم العميل");
        NotNull(entity.Phone, "رقم الهاتف");
    }
}
