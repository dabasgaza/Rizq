using Domain.Models;

namespace Service.Validation;

/// <summary>
/// أداة تحقق من صحة كيان المصروف. تتحقق من أن الوصف غير فارغ وأن المبلغ قيمة موجبة.
/// </summary>
public class ExpenseValidator : ValidatorBase<Expense>
{
    protected override void ValidateEntity(Expense entity)
    {
        NotNull(entity.Description, "الوصف");
        Positive(entity.Amount, "المبلغ");
    }
}
