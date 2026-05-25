namespace Domain.Dtos;

/// <summary>DTO لعرض المصروفات في الجدول والتقارير — يُستخدم في ExpensesPage</summary>
public record ExpenseDto(
    int Id,
    DateTime Date,
    string Category,
    string Description,
    decimal Amount
);
