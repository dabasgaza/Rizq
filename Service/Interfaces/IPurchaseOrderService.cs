using Domain.Dtos;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface IPurchaseOrderService
{
    Task<Result<List<PurchaseOrderDto>>> GetAllAsync();
    Task<Result<PurchaseOrderDto?>> GetByIdAsync(int id);
    Task<Result<PurchaseOrder?>> GetEntityByIdAsync(int id);
    Task<Result<PurchaseOrderDto>> CreateAsync(PurchaseOrder entity);
}
