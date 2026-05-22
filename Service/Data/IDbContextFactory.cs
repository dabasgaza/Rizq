using Microsoft.EntityFrameworkCore;

namespace Service.Data;

public interface IDbContextFactory
{
    AppDbContext Create();
}

public class DbContextFactory : IDbContextFactory
{
    private readonly DbContextOptions<AppDbContext> _options;

    public DbContextFactory(DbContextOptions<AppDbContext> options)
    {
        _options = options;
    }

    public AppDbContext Create()
    {
        return new AppDbContext(_options);
    }
}
