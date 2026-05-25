using Domain.Dtos;
using Domain.Enums;
using Service.Common;

namespace Service.Interfaces;

/// <summary>
/// واجهة خدمة لوحة التحكم الرئيسية (Dashboard) — تُعرِّف العقد البرمجي للاستعلامات الإحصائية.
/// </summary>
public interface IDashboardService
{
    /// <summary>
    /// يجلب مؤشرات الأداء الرئيسية والملخص الإحصائي للوحة التحكم للفترة الزمنية المحددة.
    /// </summary>
    /// <param name="period">الفترة الزمنية المحددة للتصفية</param>
    /// <returns>كائن DashboardSummaryDto محصوراً داخل Result</returns>
    Task<Result<DashboardSummaryDto>> GetSummaryAsync(DashboardPeriod period);
}
