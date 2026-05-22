namespace Domain.Dtos;

public record SupplierDto(
    int Id,
    string Name,
    string Phone,
    string Address,
    decimal Balance
);
