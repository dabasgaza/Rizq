# Rizq - Next Steps & Developer Handover Plan

Welcome, agent! This document serves as your guide to the **Rizq (ريزق)** codebase. It outlines the project's architecture, current implementation status, known gaps, and a step-by-step roadmap for next steps.

---

## 1. Project Overview & Tech Stack
**Rizq** is a modern Point of Sale (POS) and inventory management system designed for small-to-medium retail businesses.
* **UI Framework**: Windows Presentation Foundation (WPF) targeting **.NET 10.0**.
* **Styling**: Modern Material Design 3 via the `MaterialDesignThemes` WPF library. Supports dynamic theme switching (Dark/Light) and runtime font scaling.
* **Localization**: The application UI is localized in **Arabic (RTL)**.
* **Database**: MS SQL Server using **Entity Framework Core (EF Core)**.
* **Language Features**: Uses C# 12+ features, including primary constructors and record types for DTOs.
* **Design Patterns**: 
  * Dependency Injection (DI) managed via `Microsoft.Extensions.Hosting.IHost`.
  * Service layer pattern wrapping business logic and database interactions.
  * Validation layer using custom validators executing a `Result` wrapper pattern.

---

## 2. Architecture & File Structure
The solution is split into three main projects:

```
Rizq/
│
├── Domain/                   # Domain entities and database configurations
│   ├── Configurations/       # EF Core EntityTypeConfiguration classes
│   ├── Dtos/                 # Immutable C# record structures for UI-bound data
│   └── Models/               # Entity models (Category, Product, ProductBatch, Customer, etc.)
│
├── Service/                  # Business Logic Layer
│   ├── Common/               # General utilities (e.g., Result<T> pattern wrapper)
│   ├── Data/                 # EF DbContext, IDbContextFactory, and DB Interceptors
│   ├── Interfaces/           # Service interfaces (IProductService, ICustomerService, etc.)
│   ├── Services/             # Service implementations
│   └── Validation/           # Input validator logic (IValidator<T>)
│
└── Ui/                       # WPF Presentation Layer
    ├── Controls/             # Reusable UI controls (e.g., StatCard)
    ├── Pages/                # Main application screens (Dashboard, Products, Sales, etc.)
    │   └── Dialogs/          # MaterialDesign DialogHost popups (ProductDialog, SaleDialog, etc.)
    ├── Services/             # Presentation-level services (IMessagingService)
    ├── Themes/               # Dark/Light colors, style resources, and ThemeManager
    ├── App.xaml / App.xaml.cs # DI Registration and application entry point
    └── MainWindow.xaml / .cs # Main window shell with Navigation Rail
```

---

## 3. Database & Entity Schema
Here are the primary models and their relationships:
* **Category** (has many Products)
* **UnitOfMeasure** (has many Products)
* **Product** (active/inactive flag, Category, UnitOfMeasure, SellPrice, CostPrice, CurrentStock, MinStock, has many ProductBatches)
* **ProductBatch** (BatchNo, ExpiryDate, Quantity, CostPrice, maps to Product)
* **Customer** (Name, Phone, Address, TotalDebt, has many Sales and DebtPayments)
* **CustomerDebtPayment** (CustomerId, Amount, Date, Notes)
* **Supplier** (Name, Phone, Address, Balance, has many PurchaseOrders)
* **PurchaseOrder / PurchaseOrderItem** (SupplierId, OrderDate, Total, IsPaid, maps items to Product and ProductBatch)
* **Sale / SaleItem** (CustomerId, SaleDate, SubTotal, Discount, Total, PaymentMethod, Status, maps items to Product and ProductBatch)
* **Payment** (tracks payments related to sales or supplier orders)
* **User** (Username, PasswordHash, FullName, IsActive)

---

## 4. Current Implementation Status
| Feature Area | Sub-Component | Status | Description |
| :--- | :--- | :--- | :--- |
| **System Shell** | Main Window & Layout | **Complete** | Seamless borderless titlebar, custom control buttons, Navigation Rail. |
| **System Shell** | Theme / Font Scaling | **Complete** | Dark/Light toggle and font resizing (50%-200%) via `ThemeManager`. |
| **Dashboard** | Stats / Overview | **Partial** | Displays hardcoded or simple summary stats; needs dynamic sales/expense queries. |
| **Products** | Product CRUD | **Complete** | CRUD operations, category filtering, search, and DialogHost validation. |
| **Customers** | Customer CRUD | **Complete** | CRUD operations, search, delete constraints. |
| **Sales** | Sale Entry | **Complete** | Create sales via `SaleDialog` with multi-product selections and discount calculations. |
| **Expenses** | Expense CRUD | **Complete** | CRUD operations for recording daily operational expenses. |
| **Settings** | UI Settings / Actions | **Complete** | Reset, Backup, and Restore database mechanisms. |
| **Suppliers** | Vendor Management | **Missing** | No pages or services created for Suppliers. |
| **Purchases** | Inventory Incoming | **Missing** | No purchase order entry or tracking pages. |
| **User Access** | Auth & Login | **Missing** | No login dialog or session validation (app starts directly to MainWindow). |

---

## 5. Identified Gaps & Technical Debt (Priority Fixes)
When taking over, prioritize these crucial architectural gaps:

### A. Missing Stock Deduction on Sale
* **Issue**: When a Sale is finalized in `SaleService.CreateAsync`, it simply adds the sale entity. It does **not** decrement `Product.CurrentStock` or adjust the quantities of selected `ProductBatch` records.
* **Solution**: Wrap the sale creation in a database transaction. For each item in the sale, subtract the quantity from `Product.CurrentStock` and update/deplete the matching `ProductBatch` quantity.

### B. Missing Customer Debt Updates
* **Issue**: When a Sale is made to a customer with status "Debt" (or an unpaid remainder), the customer's `TotalDebt` property is never updated.
* **Solution**: Calculate the unpaid portion of the sale and add it to `Customer.TotalDebt`.

### C. Missing Customer Debt Payment Logic
* **Issue**: There is a `CustomerDebtPayment` model but no UI or Service logic to receive payments from a customer to pay down their debt.
* **Solution**: Create a `CustomerDebtPaymentDialog` and service method to register a payment, add a `CustomerDebtPayment` record, and subtract the payment amount from `Customer.TotalDebt`.

### D. EnsureCreated vs. EF Core Migrations
* **Issue**: `App.xaml.cs` runs `db.Database.EnsureCreated()`. This is great for prototyping but does not support schema updates as the app evolves.
* **Solution**: Transition to EF Core Migrations. Generate an initial migration (`Add-Migration Initial`) and update the startup to run `db.Database.Migrate()` instead of `EnsureCreated()`.

---

## 6. Implementation Roadmap (Phase-by-Phase)

### Phase 1: Fix Core Business Transaction Rules
1. **Stock Deduction**:
   * Modify `SaleService.CreateAsync` to check stock availability.
   * If stock is sufficient, deduct `Product.CurrentStock`.
   * If using batches, track and deduct from `ProductBatch.Quantity`. If a batch is fully depleted, handle it gracefully.
2. **Customer Debt Hook**:
   * Modify `SaleService` to increase `Customer.TotalDebt` if the sale's status is debt/unpaid.
   * Create a UI command on `CustomersPage` to "Record Payment" (تسجيل دفعة سداد).
   * Implement `RecordDebtPaymentAsync` in `CustomerService` which creates a `CustomerDebtPayment` and updates `Customer.TotalDebt`.

### Phase 2: Set Up Database Migrations
1. Open Package Manager Console or run:
   ```powershell
   dotnet ef migrations add InitialCreate --project Service --startup-project Ui
   ```
2. Replace `db.Database.EnsureCreated()` in `Ui/App.xaml.cs` with:
   ```csharp
   db.Database.Migrate();
   ```

### Phase 3: Implement Supplier & Purchase Management
1. **Supplier Management**:
   * Create `SuppliersPage.xaml` and `SuppliersPage.xaml.cs`.
   * Add a `SupplierService` implementing CRUD operations.
   * Add a navigation button in the NavRail for "Suppliers" (الموردين).
2. **Purchase Orders**:
   * Create a `PurchaseOrdersPage.xaml` and `PurchaseOrderService`.
   * Implement a dialog to create purchase orders. finalize incoming purchase orders to **increase** `Product.CurrentStock` and insert new `ProductBatch` records with cost prices and expiry dates.

### Phase 4: Categories & UOM Management Page
* Currently, categories are passed to the product dialog as a lookup.
* Implement a settings tab or a standalone page to manage (Add/Edit/Delete) **Categories** (`Category`) and **Units of Measure** (`UnitOfMeasure`).

### Phase 5: Authentication & User Session
1. **User Table Integration**:
   * Create a `LoginPage.xaml` shown before `MainWindow`.
   * Implement password hashing (e.g., BCrypt or PBKDF2) in a helper service.
   * Seed a default admin user if the `Users` table is empty.
2. **Session / Audit**:
   * Track the logged-in user in a static session manager.
   * Update database interceptors to automatically log created/modified auditing properties if needed.

---

## 7. UI / Styling Guidelines for WPF
When building new pages or dialogs:
* **Theme Styling**: Always use styles defined in `Ui/Themes/Styles/`. Avoid hardcoding font sizes, margins, or background colors.
* **Brushing**: Use dynamic resource lookups so dark mode operates seamlessly:
  * Primary color: `{DynamicResource PrimaryMainBrush}`
  * Texts: `{DynamicResource TextPrimaryBrush}`, `{DynamicResource TextSecondaryBrush}`
  * Surface backgrounds: `{DynamicResource SurfaceBrush}` or `{DynamicResource SurfaceContainerLowBrush}`
* **Dialogs**: Utilize `md:DialogHost` with the identifier `"RootDialog"`. Follow the pattern in `ProductDialog.xaml` for layout constraints and button actions.
* **Layouts**: Maintain RTL alignment (`FlowDirection="RightToLeft"` is set on parent controls where appropriate).
