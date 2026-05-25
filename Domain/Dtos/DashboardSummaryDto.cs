using System.Collections.Generic;

namespace Domain.Dtos;

/// <summary>
/// كائن نقل البيانات (DTO) الذي يحمل مؤشرات الأداء الرئيسية وكافة بيانات الإحصائيات للوحة التحكم.
/// </summary>
public record DashboardSummaryDto(
    decimal PeriodSalesTotal,
    int PeriodSalesCount,
    decimal PeriodExpensesTotal,
    int TotalProducts,
    int TotalCustomers,
    int LowStockCount,
    List<SaleDto> RecentSales,
    List<ExpenseDto> RecentExpenses
)
{
    /// <summary>
    /// صافي الربح للفترة المحددة (المبيعات - المصروفات).
    /// يتم حسابه تلقائياً عند بناء الكائن بناءً على إجمالي المبيعات والمصروفات.
    /// </summary>
    public decimal PeriodNetProfit { get; } = PeriodSalesTotal - PeriodExpensesTotal;
}
