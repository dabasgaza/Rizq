namespace Domain.Dtos;

public record SaleDto(
    int Id,
    DateTime SaleDate,
    string CustomerName,
    decimal Total,
    string PaymentMethod
);
