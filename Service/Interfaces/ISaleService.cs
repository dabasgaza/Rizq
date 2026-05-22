using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface ISaleService
{
    Task<Result<List<SaleDto>>> GetAllAsync();
    Task<Result<SaleDto?>> GetByIdAsync(int id);
    Task<Result<Sale?>> GetEntityByIdAsync(int id);
    Task<Result<SaleDto>> CreateAsync(Sale entity);
}
