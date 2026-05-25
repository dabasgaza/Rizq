using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Domain.Dtos;
using Service.Common;
using Service.Interfaces;
using Ui.Services;

namespace Ui.Pages.Dialogs;

/// <summary>
/// نافذة كشف حساب تعرض سجل حركات المدين والدائن لكيان محدد سواء كان عميلاً أو مورداً.
/// تُستخدم هذه النافذة عند النقر على زر "كشف حساب" من صفحة العملاء أو الموردين.
/// تعرض الحركات في جدول مع إجمالي المدين وإجمالي الدائن والرصيد النهائي.
/// تسمح بتحديد نطاق تاريخي لعرض الحركات فيه، مع إمكانية تحديث النتائج تلقائياً عند تغيير التواريخ.
/// تتواصل مع الصفحة الأم عبر DialogResult = true/false عند الإغلاق.
/// </summary>
public partial class AccountStatementDialog : Window
{
    private readonly int _entityId;
    private readonly string _entityType;
    private readonly ICustomerService? _customerService;
    private readonly ISupplierService? _supplierService;
    private readonly IMessagingService _messaging;

    /// <summary>
    /// تهيئة النافذة وضبط تاريخ البداية تلقائياً على أول الشهر الحالي وتاريخ النهاية على اليوم.
    /// تستقبل معرف الكيان (عميل أو مورد) ونوعه لتتمكن من جلب الحركات المناسبة من الخدمة الصحيحة.
    /// تعرض اسم الكيان في واجهة المستخدم لتوضيح لمن يعرض الكشف.
    /// بعد التهيئة والتحميل تستدعي LoadStatementAsync لجلب البيانات تلقائياً.
    /// </summary>
    /// <param name="entityId">معرف الكيان رقمي (Id) سواء كان عميلاً أو مورداً</param>
    /// <param name="entityType">نوع الكيان النصي: "Customer" للعميل أو "Supplier" للمورد</param>
    /// <param name="entityName">الاسم النصي للكيان لعرضه في واجهة النافذة</param>
    /// <param name="customerService">خدمة العملاء — تستخدم فقط إذا كان entityType = "Customer"</param>
    /// <param name="supplierService">خدمة الموردين — تستخدم فقط إذا كان entityType = "Supplier"</param>
    /// <param name="messaging">خدمة عرض رسائل الخطأ عند فشل تحميل كشف الحساب</param>
    public AccountStatementDialog(
        int entityId,
        string entityType,
        string entityName,
        ICustomerService? customerService,
        ISupplierService? supplierService,
        IMessagingService messaging)
    {
        InitializeComponent();
        Loaded += (s, e) => { if (Owner is Ui.MainWindow main) main.ShowOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.ShowOverlay(); };
        Closed += (s, e) => { if (Owner is Ui.MainWindow main) main.HideOverlay(); else if (System.Windows.Application.Current.MainWindow is Ui.MainWindow appMain) appMain.HideOverlay(); };
        _entityId = entityId;
        _entityType = entityType;
        _customerService = customerService;
        _supplierService = supplierService;
        _messaging = messaging;

        EntityNameText.Text = entityName;

        // Set default date range: from start of current month to today
        var today = DateTime.Today;
        StartDatePicker.SelectedDate = new DateTime(today.Year, today.Month, 1);
        EndDatePicker.SelectedDate = today;

        Loaded += async (_, _) => await LoadStatementAsync();
    }

    /// <summary>
    /// يسمح بسحب النافذة وتحريكها في الشاشة عند الضغط باستمرار على زر الفأرة الأيسر في منطقة رأس النافذة.
    /// يستخدم DragMove() المدمج في WPF لتحريك النوافذ التي تم إخفاء شريط عنوانها.
    /// يُستدعى هذا الحدث من XAML عبر خاصية MouseDown على الـ Border العلوي.
    /// </summary>
    private void Header_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left)
        {
            this.DragMove();
        }
    }

    /// <summary>
    /// تقوم بجلب كشف الحساب من الخدمة المناسبة (خدمة العملاء أو الموردين) بناءً على نوع الكيان.
    /// تأخذ تاريخ البداية والنهاية المحددين من منتقي التاريخ في الواجهة.
    /// تعرض الحركات في جدول (DataGrid) وتحسب إجمالي المدين وإجمالي الدائن والرصيد النهائي.
    /// يتم تحويل تاريخ النهاية ليشمل آخر لحظة من اليوم لضمان عرض جميع حركات اليوم.
    /// في حال فشل الجلب تعرض رسالة خطأ عبر خدمة IMessagingService.
    /// </summary>
    private async Task LoadStatementAsync()
    {
        var startDate = StartDatePicker.SelectedDate ?? DateTime.MinValue;
        // Make sure the end date includes the whole day
        var endDate = EndDatePicker.SelectedDate?.Date.AddDays(1).AddTicks(-1) ?? DateTime.MaxValue;

        Result<List<LedgerTransactionDto>> result;

        if (_entityType == "Customer" && _customerService != null)
        {
            result = await _customerService.GetAccountStatementAsync(_entityId, startDate, endDate);
        }
        else if (_entityType == "Supplier" && _supplierService != null)
        {
            result = await _supplierService.GetAccountStatementAsync(_entityId, startDate, endDate);
        }
        else
        {
            return;
        }

        if (result.IsSuccess && result.Value != null)
        {
            var statement = result.Value;
            StatementGrid.ItemsSource = statement;

            // Calculate totals
            decimal totalDebit = 0;
            decimal totalCredit = 0;

            foreach (var item in statement)
            {
                totalDebit += item.Debit;
                totalCredit += item.Credit;
            }

            TotalDebitText.Text = totalDebit.ToString("N2");
            TotalCreditText.Text = totalCredit.ToString("N2");

            // Final balance is the RunningBalance of the last item
            decimal finalBalance = statement.Count > 0 ? statement[^1].RunningBalance : 0;
            FinalBalanceText.Text = finalBalance.ToString("N2");
        }
        else
        {
            _messaging.ShowError(result.Error!);
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر "عرض". يقوم بإعادة تحميل كشف الحساب حسب التواريخ التي اختارها المستخدم.
    /// هذا مفيد بعد تعديل تاريخ البداية أو النهاية لعرض النتائج الجديدة بشكل يدوي.
    /// يستدعي الدالة LoadStatementAsync بشكل غير متزامن (async) لعدم تجميد الواجهة.
    /// </summary>
    private async void LoadStatement_Click(object sender, RoutedEventArgs e)
    {
        await LoadStatementAsync();
    }

    /// <summary>
    /// معالج حدث تغيير التاريخ في منتقي التاريخ (DatePicker).
    /// يتم استدعاؤه تلقائياً عندما يغير المستخدم تاريخ البداية أو تاريخ النهاية.
    /// يتحقق أولاً من أن النافذة قد تم تحميلها بالكامل (IsLoaded) وأن كلا التاريخين محددين.
    /// يقوم بإعادة تحميل كشف الحساب تلقائياً بدون انتظار النتيجة (async void مع تجاهل Task).
    /// </summary>
    private void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded && StartDatePicker.SelectedDate.HasValue && EndDatePicker.SelectedDate.HasValue)
        {
            _ = LoadStatementAsync();
        }
    }

    /// <summary>
    /// معالج حدث الضغط على زر الإغلاق (Close). يقوم بإغلاق النافذة وإرجاع DialogResult = false.
    /// هذه القيمة تخبر الصفحة الأم أن المستخدم أغلاق النافذة بدون رغبة في حفظ أي تغيير.
    /// يتم التعامل مع إخفاء الـ Overlay تلقائياً عبر حدث Closed المربوط في المُنشئ.
    /// </summary>
    private void CloseBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
