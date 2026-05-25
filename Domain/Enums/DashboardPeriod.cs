namespace Domain.Enums;

/// <summary>
/// الفترات الزمنية المتاحة لتصفية بيانات لوحة التحكم.
/// </summary>
public enum DashboardPeriod
{
    /// <summary>اليوم الحالي (من 00:00:00 إلى 23:59:59)</summary>
    Today,
    
    /// <summary>الأسبوع الحالي (من يوم الاثنين الماضي إلى اليوم الحالي)</summary>
    ThisWeek,
    
    /// <summary>الشهر الحالي (من بداية الشهر الحالي إلى اليوم الحالي)</summary>
    ThisMonth,
    
    /// <summary>العام الحالي (من أول يناير للعام الحالي إلى اليوم الحالي)</summary>
    ThisYear
}
