namespace Domain.Dtos;

public record CustomerDto(
    int Id,
    string Name,
    string Phone,
    string Address,
    decimal TotalDebt
);
