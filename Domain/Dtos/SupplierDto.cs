namespace Domain.Dtos;

/// <summary>DTO لعرض بيانات المورد في الجدول والتقارير — يُستخدم في SuppliersPage</summary>
public record SupplierDto(
    int Id,
    string Name,
    string Phone,
    string Address,
    decimal Balance
);
