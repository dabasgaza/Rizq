namespace Domain.Dtos;

public record PurchaseOrderDto(
    int Id,
    int SupplierId,
    string SupplierName,
    DateTime OrderDate,
    decimal Total,
    bool IsPaid
);
