namespace Domain.Dtos;

public record ExpenseDto(
    int Id,
    DateTime Date,
    string Category,
    string Description,
    decimal Amount
);
