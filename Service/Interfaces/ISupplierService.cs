using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface ISupplierService
{
    Task<Result<List<SupplierDto>>> GetAllAsync();
    Task<Result<SupplierDto?>> GetByIdAsync(int id);
    Task<Result<Supplier?>> GetEntityByIdAsync(int id);
    Task<Result<SupplierDto>> CreateAsync(Supplier entity);
    Task<Result<SupplierDto>> UpdateAsync(Supplier entity);
    Task<Result> DeleteAsync(int id);
}
