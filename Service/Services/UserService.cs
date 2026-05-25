using Domain.Models;
using Microsoft.EntityFrameworkCore;
using Service.Common;
using Service.Data;
using Service.Interfaces;

namespace Service.Services;

public class UserService : IUserService
{
    private readonly IDbContextFactory _dbContextFactory;

    public UserService(IDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<Result<User>> AuthenticateAsync(string username, string password)
    {
        try
        {
            using var context = _dbContextFactory.Create();
            var user = await context.Users.FirstOrDefaultAsync(u => u.Username == username);
            
            if (user == null || !user.IsActive)
            {
                return Result<User>.Failure("اسم المستخدم أو كلمة المرور غير صحيحة.");
            }

            if (!PasswordHasher.VerifyPassword(password, user.PasswordHash))
            {
                return Result<User>.Failure("اسم المستخدم أو كلمة المرور غير صحيحة.");
            }

            return Result<User>.Success(user);
        }
        catch (Exception ex)
        {
            return Result<User>.Failure($"حدث خطأ أثناء تسجيل الدخول: {ex.Message}");
        }
    }

    public async Task<Result<User>> CreateAsync(User user, string plainPassword)
    {
        try
        {
            using var context = _dbContextFactory.Create();

            if (await context.Users.AnyAsync(u => u.Username == user.Username))
            {
                return Result<User>.Failure("اسم المستخدم موجود بالفعل.");
            }

            user.PasswordHash = PasswordHasher.HashPassword(plainPassword);
            
            context.Users.Add(user);
            await context.SaveChangesAsync();
            
            return Result<User>.Success(user);
        }
        catch (Exception ex)
        {
            return Result<User>.Failure($"حدث خطأ أثناء إضافة المستخدم: {ex.Message}");
        }
    }

    public async Task<Result> SeedDefaultAdminAsync()
    {
        try
        {
            using var context = _dbContextFactory.Create();
            if (!await context.Users.AnyAsync())
            {
                var admin = new User
                {
                    Username = "admin",
                    PasswordHash = PasswordHasher.HashPassword("admin123"),
                    FullName = "مدير النظام",
                    Role = "Admin",
                    IsActive = true
                };

                context.Users.Add(admin);
                await context.SaveChangesAsync();
            }
            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"حدث خطأ أثناء إعداد حساب المدير: {ex.Message}");
        }
    }

    public async Task<Result<List<User>>> GetAllAsync()
    {
        try
        {
            using var context = _dbContextFactory.Create();
            var users = await context.Users.ToListAsync();
            return Result<List<User>>.Success(users);
        }
        catch (Exception ex)
        {
            return Result<List<User>>.Failure($"حدث خطأ أثناء جلب المستخدمين: {ex.Message}");
        }
    }

    public async Task<Result> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        try
        {
            using var context = _dbContextFactory.Create();
            var user = await context.Users.FindAsync(userId);
            
            if (user == null)
            {
                return Result.Failure("المستخدم غير موجود.");
            }

            if (!PasswordHasher.VerifyPassword(oldPassword, user.PasswordHash))
            {
                return Result.Failure("كلمة المرور القديمة غير صحيحة.");
            }

            user.PasswordHash = PasswordHasher.HashPassword(newPassword);
            await context.SaveChangesAsync();

            return Result.Success();
        }
        catch (Exception ex)
        {
            return Result.Failure($"حدث خطأ أثناء تغيير كلمة المرور: {ex.Message}");
        }
    }
}
