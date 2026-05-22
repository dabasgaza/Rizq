using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface IExpenseService
{
    Task<Result<List<ExpenseDto>>> GetAllAsync();
    Task<Result<ExpenseDto?>> GetByIdAsync(int id);
    Task<Result<Expense?>> GetEntityByIdAsync(int id);
    Task<Result<ExpenseDto>> CreateAsync(Expense entity);
    Task<Result<ExpenseDto>> UpdateAsync(Expense entity);
    Task<Result> DeleteAsync(int id);
}
