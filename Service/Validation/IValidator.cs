using Service.Common;

namespace Service.Validation;

public interface IValidator<T>
{
    Result Validate(T entity);
}
