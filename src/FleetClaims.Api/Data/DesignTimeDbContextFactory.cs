using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FleetClaims.Api.Data;

/// <summary>
/// Used only by `dotnet ef` so migrations are always generated for SQL Server, even though the
/// running app falls back to the in-memory provider when no connection string is configured.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FleetDbContext>
{
    public FleetDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FleetDbContext>()
            .UseSqlServer("Server=localhost;Database=FleetClaims;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new FleetDbContext(options);
    }
}
