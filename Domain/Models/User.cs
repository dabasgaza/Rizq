using PropertyChanged;

namespace Domain.Models;

/// <summary>مستخدم النظام — يمثل الأشخاص المخولين بالدخول إلى النظام (موظف، مدير، محاسب)</summary>
[AddINotifyPropertyChangedInterface]
public class User
{
    /// <summary>المعرف الفريد للمستخدم</summary>
    public int Id { get; set; }

    /// <summary>اسم المستخدم المستخدم لتسجيل الدخول</summary>
    public string Username { get; set; }

    /// <summary>كلمة المرور المشفرة (Hash)</summary>
    public string PasswordHash { get; set; }

    /// <summary>الاسم الكامل للمستخدم (للشاشات والتقارير)</summary>
    public string FullName { get; set; }

    /// <summary>حالة المستخدم (نشط / غير نشط) — المعطل لا يمكنه الدخول</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>دور المستخدم (Admin / Cashier)</summary>
    public string Role { get; set; } = "Cashier";
}
