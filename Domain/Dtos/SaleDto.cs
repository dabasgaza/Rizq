namespace Domain.Dtos;

/// <summary>DTO لعرض فاتورة البيع في الجدول — يُستخدم في SalesPage</summary>
public record SaleDto(
    int Id,
    DateTime SaleDate,
    string CustomerName,
    decimal Total,
    string PaymentMethod
);
