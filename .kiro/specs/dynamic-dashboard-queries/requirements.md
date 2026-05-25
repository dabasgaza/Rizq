# Requirements Document

## Introduction

تهدف هذه الميزة إلى استبدال البيانات الساكنة في لوحة التحكم الرئيسية ببيانات ديناميكية مستعلمة مباشرة من قاعدة البيانات. حالياً تعرض لوحة التحكم أرقاماً مجمّعة بسيطة (عدد المنتجات، عدد العملاء، إجمالي المبيعات الكلي، عدد المنتجات منخفضة المخزون) إلى جانب جدولين يعرضان **جميع** فواتير البيع وجميع المصروفات دون أي تصفية زمنية.

المطلوب هو:
1. إضافة خدمة متخصصة `IDashboardService` تُنفّذ استعلامات مُحسَّنة تعيد مؤشرات الأداء الرئيسية (KPIs) مُصفَّاة حسب فترة زمنية محددة.
2. تحديث لوحة التحكم لتعرض بيانات **اليوم** افتراضياً مع إمكانية التصفية حسب فترات زمنية مُعرَّفة مسبقاً (اليوم، هذا الأسبوع، هذا الشهر، هذا العام).
3. إضافة بطاقة إحصائية جديدة لصافي الربح للفترة المحددة.
4. تحديد عدد السجلات المعروضة في جداول أحدث المبيعات والمصروفات بـ 10 سجلات فقط مرتبة تنازلياً.

## Glossary

- **Dashboard**: لوحة التحكم الرئيسية — الصفحة الأولى التي تظهر للمستخدم بعد تسجيل الدخول.
- **DashboardService**: خدمة لوحة التحكم الجديدة المسؤولة عن تنفيذ الاستعلامات الديناميكية.
- **IDashboardService**: واجهة خدمة لوحة التحكم التي تُعرِّف العقد البرمجي للاستعلامات.
- **DashboardSummaryDto**: كائن نقل البيانات الذي يحمل جميع مؤشرات الأداء الرئيسية لفترة زمنية محددة.
- **DashboardPeriod**: تعداد (Enum) يمثل الفترات الزمنية المتاحة للتصفية: اليوم، هذا الأسبوع، هذا الشهر، هذا العام.
- **KPI**: مؤشر الأداء الرئيسي — رقم ملخّص يعكس جانباً من أداء المتجر.
- **صافي الربح (Net Profit)**: إجمالي مبيعات الفترة مطروحاً منه إجمالي مصروفات الفترة.
- **أحدث المبيعات (Recent Sales)**: آخر 10 فواتير بيع مرتبة تنازلياً حسب تاريخ الفاتورة ضمن الفترة المحددة.
- **أحدث المصروفات (Recent Expenses)**: آخر 10 مصروفات مرتبة تنازلياً حسب تاريخ التسجيل ضمن الفترة المحددة.
- **StatCard**: عنصر واجهة مستخدم موجود يعرض مؤشراً رقمياً واحداً مع أيقونة وتسمية.
- **AppDbContext**: سياق قاعدة البيانات الذي يوفر الوصول إلى جداول Sales وExpenses وProducts وCustomers.
- **Result\<T\>**: نمط النتيجة المستخدم في المشروع لتغليف نتائج العمليات مع معالجة الأخطاء.

## Requirements

### Requirement 1: DashboardSummaryDto

**User Story:** As a developer, I want a unified data transfer object that carries all dashboard KPIs, so that communication between the service layer and the UI layer is clear and organized.

#### Acceptance Criteria

1. THE **DashboardSummaryDto** SHALL contain the following fields: `PeriodSalesTotal` (decimal), `PeriodSalesCount` (int), `PeriodExpensesTotal` (decimal), `PeriodNetProfit` (decimal), `TotalProducts` (int), `TotalCustomers` (int), `LowStockCount` (int), `RecentSales` (List\<SaleDto\> with a maximum of 10 items), and `RecentExpenses` (List\<ExpenseDto\> with a maximum of 10 items).
2. THE **DashboardSummaryDto** SHALL be defined as a `record` in the `Domain.Dtos` namespace to match existing project patterns.
3. THE **DashboardSummaryDto** SHALL always compute `PeriodNetProfit` as `PeriodSalesTotal - PeriodExpensesTotal` within its record constructor, such that `PeriodNetProfit` cannot be set independently by the caller.
4. WHEN constructing a **DashboardSummaryDto**, THE **DashboardService** SHALL pass `PeriodSalesTotal` and `PeriodExpensesTotal` as raw totals and SHALL NOT pass a pre-computed net profit value.

### Requirement 2: DashboardPeriod Enum

**User Story:** As a user, I want to filter dashboard data by predefined time periods, so that I can compare daily, weekly, monthly, and yearly performance easily.

#### Acceptance Criteria

1. THE system SHALL support four time period values for dashboard filtering: `Today`, `ThisWeek`, `ThisMonth`, and `ThisYear`.
2. WHEN the user selects `Today`, THE **DashboardService** SHALL filter records where the record date falls between 00:00:00 and 23:59:59 of the current calendar date.
3. WHEN the user selects `ThisWeek`, THE **DashboardService** SHALL filter records where the record date falls between 00:00:00 on the most recent Monday and 23:59:59 on the current day inclusive.
4. WHEN the user selects `ThisMonth`, THE **DashboardService** SHALL filter records where the record date falls between 00:00:00 on the first day of the current month and 23:59:59 on the current day inclusive.
5. WHEN the user selects `ThisYear`, THE **DashboardService** SHALL filter records where the record date falls between 00:00:00 on January 1st of the current year and 23:59:59 on the current day inclusive, strictly excluding any records dated before January 1st of the current year.
6. WHEN the **DashboardPage** is first loaded, THE system SHALL use `Today` as the default period.

### Requirement 3: IDashboardService / DashboardService

**User Story:** As a developer, I want a dedicated service for dashboard queries, so that the queries are optimized and separated from other entity services.

#### Acceptance Criteria

1. THE **IDashboardService** SHALL expose a single method: `Task<Result<DashboardSummaryDto>> GetSummaryAsync(DashboardPeriod period)`.
2. THE **DashboardService** SHALL implement `IDashboardService` and SHALL be registered in the DI container using `AddScoped<IDashboardService, DashboardService>()`.
3. WHEN `GetSummaryAsync` is invoked, THE **DashboardService** SHALL execute all required queries using no more than 2 database round-trips against a single `AppDbContext` instance, covering: sum of `Total` from `Sales` filtered by period, count of `Sales` filtered by period, sum of `Amount` from `Expenses` filtered by period, count of active products (`IsActive == true`) from `Products`, count of records from `Customers`, count of products where `CurrentStock <= MinStock` from `Products`, last 10 sales filtered by period ordered descending by `SaleDate`, and last 10 expenses filtered by period ordered descending by `Date`.
4. IF a database error occurs during query execution, THEN THE **DashboardService** SHALL return `Result.Failure` with an error message indicating the nature of the database failure; THE **DashboardService** SHALL also attempt to log the error via `ILogger`, and if logging itself fails, the failure result SHALL still be returned to the caller.
5. THE **DashboardService** SHALL use `IDbContextFactory<AppDbContext>` to create the database context, consistent with the existing project pattern.

### Requirement 4: DashboardPage UI Updates

**User Story:** As a user, I want the dashboard to automatically display today's data when opened and allow me to switch time periods, so that I can make decisions based on current and accurate data.

#### Acceptance Criteria

1. WHEN the `DashboardPage` becomes visible to the user, THE **DashboardPage** SHALL automatically load data using the default period `DashboardPeriod.Today`.
2. THE **DashboardPage** SHALL display period selection controls (Today, This Week, This Month, This Year) positioned above all KPI StatCards and data grids.
3. WHEN the user selects a different time period and no service error occurs, THE **DashboardPage** SHALL reload all dashboard data for the new period within 3 seconds.
4. THE **DashboardPage** SHALL display a new StatCard for "صافي الربح" (Net Profit) showing `PeriodNetProfit` alongside the existing cards.
5. THE **DashboardPage** SHALL update the sales StatCard to display `PeriodSalesTotal` for the selected period instead of the all-time total.
6. THE **DashboardPage** SHALL display in the Recent Sales grid only the last 10 invoices filtered by the selected period, ordered descending by date.
7. THE **DashboardPage** SHALL display in the Recent Expenses grid only the last 10 expenses filtered by the selected period, ordered descending by date.
8. IF `IDashboardService` returns a failure result on the first load (no prior data exists), THEN THE **DashboardPage** SHALL display an error message indicating the failure reason and SHALL NOT display any KPI cards or grid data.
9. IF `IDashboardService` returns a failure result on a subsequent load (prior data already displayed), THEN THE **DashboardPage** SHALL display an error message indicating the failure reason and SHALL keep the previously loaded UI elements visible.
10. WHILE data is being fetched from `IDashboardService`, THE **DashboardPage** SHALL display a loading indicator; WHEN the fetch completes (success or failure), THE **DashboardPage** SHALL hide the loading indicator.
11. THE **DashboardPage** SHALL use `IDashboardService` instead of the four separate services currently used (`IProductService`, `ICustomerService`, `ISaleService`, `IExpenseService`).

### Requirement 5: Dependency Injection Registration

**User Story:** As a developer, I want `IDashboardService` to be correctly registered in the DI container, so that the dependency injection system can automatically provide it to `DashboardPage`.

#### Acceptance Criteria

1. THE **App** SHALL register `IDashboardService` with its implementation `DashboardService` using `AddScoped<IDashboardService, DashboardService>()` in `App.xaml.cs`.
2. THE **DashboardPage** constructor SHALL declare a parameter of type `IDashboardService` so that the DI container can inject the implementation automatically at runtime.
