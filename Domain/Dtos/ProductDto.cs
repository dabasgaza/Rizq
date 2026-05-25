namespace Domain.Dtos;

/// <summary>DTO لعرض المنتج في الجداول والقوائم المنسدلة — يُستخدم في ProductsPage و SaleDialog و PurchaseOrderDialog</summary>
public record ProductDto(
    int Id,
    string Name,
    string Barcode,
    string CategoryName,
    decimal CurrentStock,
    decimal SellPrice,
    decimal CostPrice
);
