namespace Domain.Dtos;

/// <summary>DTO لعرض بيانات العميل في الجداول والتقارير — يُستخدم في CustomersPage و AccountStatementDialog</summary>
public record CustomerDto(
    int Id,
    string Name,
    string Phone,
    string Address,
    decimal TotalDebt,
    decimal CreditLimit
);
