using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MediCore.Infrastructure.Persistence;

public class AppDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer("Server=127.0.0.1,1433;Database=MediCoreDesignTime;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True");

        return new AppDbContext(optionsBuilder.Options);
    }
}
