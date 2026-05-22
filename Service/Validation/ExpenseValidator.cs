using Domain.Models;

namespace Service.Validation;

public class ExpenseValidator : ValidatorBase<Expense>
{
    protected override void ValidateEntity(Expense entity)
    {
        NotNull(entity.Description, "الوصف");
        Positive(entity.Amount, "المبلغ");
    }
}
