using Domain.Dtos;
using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;
using Service.Validation;

namespace Service.Services;

public class CustomerService(IDbContextFactory factory, IValidator<Customer> validator) : ICustomerService
{
    public async Task<Result<List<CustomerDto>>> GetAllAsync()
    {
        try
        {
            using var db = factory.Create();
            var customers = await db.Customers
                .Select(c => new CustomerDto(
                    c.Id,
                    c.Name,
                    c.Phone,
                    c.Address,
                    c.TotalDebt
                ))
                .ToListAsync();
            return Result<List<CustomerDto>>.Success(customers);
        }
        catch (Exception ex)
        {
            return Result<List<CustomerDto>>.Failure(ex.Message);
        }
    }

    public async Task<Result<CustomerDto?>> GetByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var customer = await db.Customers
                .Where(c => c.Id == id)
                .Select(c => new CustomerDto(
                    c.Id,
                    c.Name,
                    c.Phone,
                    c.Address,
                    c.TotalDebt
                ))
                .FirstOrDefaultAsync();
            return Result<CustomerDto?>.Success(customer);
        }
        catch (Exception ex)
        {
            return Result<CustomerDto?>.Failure(ex.Message);
        }
    }

    /// <summary>جلب كيان العميل كاملاً للتعديل عبر الـ Dialog Binding</summary>
    public async Task<Result<Customer?>> GetEntityByIdAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Customers.FindAsync(id);
            return Result<Customer?>.Success(entity);
        }
        catch (Exception ex)
        {
            return Result<Customer?>.Failure(ex.Message);
        }
    }

    /// <summary>إضافة عميل جديد بعد التحقق من الصحة</summary>
    public async Task<Result<CustomerDto>> CreateAsync(Customer entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<CustomerDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Customers.Add(entity);
            await db.SaveChangesAsync();

            return Result<CustomerDto>.Success(new CustomerDto(
                entity.Id, entity.Name, entity.Phone, entity.Address, entity.TotalDebt));
        }
        catch (Exception ex)
        {
            return Result<CustomerDto>.Failure(ex.Message);
        }
    }

    /// <summary>تحديث بيانات عميل</summary>
    public async Task<Result<CustomerDto>> UpdateAsync(Customer entity)
    {
        var validation = validator.Validate(entity);
        if (!validation.IsSuccess)
            return Result<CustomerDto>.Failure(validation.Error!);

        try
        {
            using var db = factory.Create();
            db.Customers.Update(entity);
            await db.SaveChangesAsync();

            return Result<CustomerDto>.Success(new CustomerDto(
                entity.Id, entity.Name, entity.Phone, entity.Address, entity.TotalDebt));
        }
        catch (Exception ex)
        {
            return Result<CustomerDto>.Failure(ex.Message);
        }
    }

    /// <summary>حذف عميل مع التحقق من عدم وجود مبيعات/ديون مرتبطة</summary>
    public async Task<Result> DeleteAsync(int id)
    {
        try
        {
            using var db = factory.Create();
            var entity = await db.Customers.FindAsync(id);
            if (entity is null)
                return Result.Failure("العميل غير موجود");

            if (await db.Sales.AnyAsync(s => s.CustomerId == id))
                return Result.Failure("لا يمكن حذف العميل لأنه لديه مبيعات مسجلة");

            if (await db.CustomerDebtPayments.AnyAsync(d => d.CustomerId == id))
                return Result.Failure("لا يمكن حذف العميل因为他 لديه مدفوعات ديون مرتبطة");

            db.Customers.Remove(entity);
            await db.SaveChangesAsync();
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    /// <summary>تسجيل دفعة سداد ديون للعميل وتحديث إجمالي الدين</summary>
    public async Task<Result> RecordDebtPaymentAsync(int customerId, decimal amount, string notes)
    {
        if (amount <= 0)
            return Result.Failure("قيمة السداد يجب أن تكون أكبر من صفر");

        try
        {
            using var db = factory.Create();
            using var transaction = await db.Database.BeginTransactionAsync();
            try
            {
                var customer = await db.Customers.FindAsync(customerId);
                if (customer is null)
                    return Result.Failure("العميل غير موجود");

                if (amount > customer.TotalDebt)
                    return Result.Failure($"قيمة السداد ({amount:N2}) أكبر من إجمالي الدين الحالي للعميل ({customer.TotalDebt:N2})");

                // 1. إنشاء سجل سداد دين العميل
                var debtPayment = new CustomerDebtPayment
                {
                    CustomerId = customerId,
                    Amount = amount,
                    Date = DateTime.Now,
                    Notes = notes
                };
                db.CustomerDebtPayments.Add(debtPayment);

                // 2. تحديث إجمالي دين العميل
                customer.TotalDebt -= amount;

                // 3. إضافة سجل للمدفوعات العامة (Payment) كمرجع
                var payment = new Payment
                {
                    Amount = amount,
                    Date = DateTime.Now,
                    PaymentMethod = "نقدي", // السداد يكون نقداً بشكل افتراضي
                    ReferenceType = "CustomerDebtPayment",
                    ReferenceId = 0
                };
                db.Payments.Add(payment);

                await db.SaveChangesAsync();

                // تحديث ReferenceId بالمعرف الناتج عن الحفظ
                payment.ReferenceId = debtPayment.Id;
                await db.SaveChangesAsync();

                await transaction.CommitAsync();
                return Result.Success();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Result.Failure(ex.Message);
            }
        }
        catch (Exception ex)
        {
            return Result.Failure(ex.Message);
        }
    }
}