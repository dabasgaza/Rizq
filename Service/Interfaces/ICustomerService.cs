using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface ICustomerService
{
    Task<Result<List<CustomerDto>>> GetAllAsync();
    Task<Result<CustomerDto?>> GetByIdAsync(int id);
    Task<Result<Customer?>> GetEntityByIdAsync(int id);
    Task<Result<CustomerDto>> CreateAsync(Customer entity);
    Task<Result<CustomerDto>> UpdateAsync(Customer entity);
    Task<Result> DeleteAsync(int id);
    Task<Result> RecordDebtPaymentAsync(int customerId, decimal amount, string notes);
}
