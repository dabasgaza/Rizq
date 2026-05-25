namespace Domain.Dtos;

/// <summary>DTO لعرض أمر الشراء في الجدول — يُستخدم في PurchaseOrdersPage</summary>
public record PurchaseOrderDto(
    int Id,
    int SupplierId,
    string SupplierName,
    DateTime OrderDate,
    decimal Total,
    decimal PaidAmount,
    string PaymentStatus
)
{
    /// <summary>المبلغ المتبقي غير المدفوع من الفاتورة</summary>
    public decimal RemainingAmount => Total - PaidAmount;
}
