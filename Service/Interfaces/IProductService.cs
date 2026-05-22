using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface IProductService
{
    Task<Result<List<ProductDto>>> GetAllAsync();
    Task<Result<ProductDto?>> GetByIdAsync(int id);
    Task<Result<Product?>> GetEntityByIdAsync(int id);
    Task<Result<ProductDto>> CreateAsync(Product entity);
    Task<Result<ProductDto>> UpdateAsync(Product entity);
    Task<Result> DeleteAsync(int id);
}
