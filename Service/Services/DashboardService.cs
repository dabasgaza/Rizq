using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Domain.Dtos;
using Domain.Enums;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Service.Common;
using Service.Data;
using Service.Interfaces;

namespace Service.Services;

/// <summary>
/// خدمة لوحة التحكم — تنفيذ الاستعلامات الإحصائية والديناميكية لبيانات لوحة الإحصائيات.
/// تم تحسين الأداء لتقليل عدد رحلات قاعدة البيانات إلى رحلتين كحد أقصى.
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly IDbContextFactory _dbContextFactory;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(IDbContextFactory dbContextFactory, ILogger<DashboardService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task<Result<DashboardSummaryDto>> GetSummaryAsync(DashboardPeriod period)
    {
        try
        {
            // 1. تحديد النطاق الزمني بناءً على الفترة المطلوبة
            DateTime startDate;
            DateTime endDate = DateTime.Today.Date.AddHours(23).AddMinutes(59).AddSeconds(59).AddMilliseconds(999);

            switch (period)
            {
                case DashboardPeriod.Today:
                    startDate = DateTime.Today;
                    break;
                case DashboardPeriod.ThisWeek:
                    // حساب أول يوم في الأسبوع الحالي (الاثنين)
                    int diff = (7 + (DateTime.Today.DayOfWeek - DayOfWeek.Monday)) % 7;
                    startDate = DateTime.Today.AddDays(-diff);
                    break;
                case DashboardPeriod.ThisMonth:
                    startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                    break;
                case DashboardPeriod.ThisYear:
                    startDate = new DateTime(DateTime.Today.Year, 1, 1);
                    break;
                default:
                    return Result<DashboardSummaryDto>.Failure("الفترة الزمنية المحددة غير مدعومة.");
            }

            using var context = _dbContextFactory.Create();

            // الرحلة الأولى لقاعدة البيانات: جلب المؤشرات الإحصائية العامة والتراكمية
            var aggregates = await context.PaymentMethods
                .Take(1)
                .Select(_ => new
                {
                    TotalProducts = context.Products.Count(p => p.IsActive),
                    TotalCustomers = context.Customers.Count(),
                    LowStockCount = context.Products.Count(p => p.CurrentStock <= p.MinStock),
                    SalesTotal = context.Sales
                        .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate)
                        .Sum(s => (decimal?)s.Total) ?? 0,
                    SalesCount = context.Sales
                        .Count(s => s.SaleDate >= startDate && s.SaleDate <= endDate),
                    ExpensesTotal = context.Expenses
                        .Where(e => e.Date >= startDate && e.Date <= endDate)
                        .Sum(e => (decimal?)e.Amount) ?? 0
                })
                .FirstOrDefaultAsync();

            if (aggregates == null)
            {
                return Result<DashboardSummaryDto>.Failure("لم يتم العثور على سجلات إحصائية أساسية.");
            }

            // الرحلة الثانية لقاعدة البيانات: جلب أحدث المبيعات وأحدث المصروفات (بحد أقصى 10 سجلات مرتبة تنازلياً)
            var lists = await context.PaymentMethods
                .Take(1)
                .Select(_ => new
                {
                    Sales = context.Sales
                        .Where(s => s.SaleDate >= startDate && s.SaleDate <= endDate)
                        .OrderByDescending(s => s.SaleDate)
                        .Take(10)
                        .Select(s => new
                        {
                            s.Id,
                            s.SaleDate,
                            CustomerName = s.Customer == null ? "عميل نقدي" : s.Customer.Name,
                            s.Total,
                            PaymentMethodName = s.PaymentMethod == null ? string.Empty : s.PaymentMethod.Name
                        })
                        .ToList(),
                    Expenses = context.Expenses
                        .Where(e => e.Date >= startDate && e.Date <= endDate)
                        .OrderByDescending(e => e.Date)
                        .Take(10)
                        .Select(e => new
                        {
                            e.Id,
                            e.Date,
                            e.Category,
                            e.Description,
                            e.Amount
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            var recentSales = lists?.Sales
                .Select(s => new SaleDto(s.Id, s.SaleDate, s.CustomerName, s.Total, s.PaymentMethodName))
                .ToList() ?? new List<SaleDto>();

            var recentExpenses = lists?.Expenses
                .Select(e => new ExpenseDto(e.Id, e.Date, e.Category, e.Description, e.Amount))
                .ToList() ?? new List<ExpenseDto>();

            var summary = new DashboardSummaryDto(
                aggregates.SalesTotal,
                aggregates.SalesCount,
                aggregates.ExpensesTotal,
                aggregates.TotalProducts,
                aggregates.TotalCustomers,
                aggregates.LowStockCount,
                recentSales,
                recentExpenses
            );

            return Result<DashboardSummaryDto>.Success(summary);
        }
        catch (Exception ex)
        {
            try
            {
                _logger.LogError(ex, "حدث خطأ أثناء جلب مؤشرات لوحة التحكم.");
            }
            catch
            {
                // تجاهل فشل تسجيل الأحداث كما تقتضي الشروط
            }
            return Result<DashboardSummaryDto>.Failure($"فشل في استعلام قاعدة البيانات: {ex.Message}");
        }
    }
}
