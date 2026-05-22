namespace Domain.Dtos;

public record ProductDto(
    int Id,
    string Name,
    string Barcode,
    string CategoryName,
    decimal CurrentStock,
    decimal SellPrice,
    decimal CostPrice
);
