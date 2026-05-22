using Service.Common;

namespace Service.Validation;

public abstract class ValidatorBase<T> : IValidator<T>
{
    private readonly List<string> _errors = [];

    public Result Validate(T entity)
    {
        _errors.Clear();
        ValidateEntity(entity);
        return _errors.Count == 0 ? Result.Success() : Result.Failure(_errors);
    }

    protected abstract void ValidateEntity(T entity);

    protected void AddError(string error) => _errors.Add(error);

    protected void NotNull(object? value, string fieldName)
    {
        if (value is null or string { Length: 0 })
            _errors.Add($"{fieldName} مطلوب");
    }

    protected void Positive(decimal value, string fieldName)
    {
        if (value < 0)
            _errors.Add($"{fieldName} يجب أن يكون قيمة موجبة");
    }
}
