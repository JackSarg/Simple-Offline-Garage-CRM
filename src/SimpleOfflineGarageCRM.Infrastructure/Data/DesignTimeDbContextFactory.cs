using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SimpleOfflineGarageCRM.Infrastructure.Data;

/// <summary>
/// Allows the EF Core tools (dotnet ef migrations add / update-database) to instantiate
/// AppDbContext at design time without running the full application host.
/// 
/// Usage:
///   dotnet ef migrations add InitialCreate
///       --project src\SimpleOfflineGarageCRM.Infrastructure
///       --startup-project src\SimpleOfflineGarageCRM.UI
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("Data Source=design_time_temp.db")
            .Options;

        return new AppDbContext(options);
    }
}
