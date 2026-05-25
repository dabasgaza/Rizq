using System.Collections.Generic;
using System.Threading.Tasks;
using Domain.Models;
using Service.Common;

namespace Service.Interfaces;

public interface IUserService
{
    Task<Result<User>> AuthenticateAsync(string username, string password);
    Task<Result<User>> CreateAsync(User user, string plainPassword);
    Task<Result> SeedDefaultAdminAsync();
    Task<Result<List<User>>> GetAllAsync();
    Task<Result> ChangePasswordAsync(int userId, string oldPassword, string newPassword);
}
