namespace Domain.Dtos;

/// <summary>DTO لعرض حركة دفتر الأستاذ — يُستخدم في كشف حساب العميل والمورد (مدين/دائن)</summary>
public record LedgerTransactionDto(
    DateTime Date,
    string Description,
    decimal Debit,   // مدين — قيمة تزيد في ذمة الطرف (زيادة الدين)
    decimal Credit,  // دائن — قيمة الدفع المسدد (تخفيض الدين)
    decimal RunningBalance  // الرصيد الجاري بعد هذه الحركة
);
