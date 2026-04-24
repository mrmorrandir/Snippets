using GearNexus.DeviationReleases.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

/// <summary>
/// Allows dotnet-ef to create AuthDbContext migrations without the API startup project.
/// Reads Auth:ConnectionString from appsettings.Development.json.
/// </summary>
public class AuthDbContextFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Path.Combine(Directory.GetCurrentDirectory(), "..", "GearNexus.DeviationReleases.API"))
            .AddJsonFile("appsettings.Development.json", optional: false)
            .Build();

        var connectionString = configuration["Auth:ConnectionString"]
            ?? throw new InvalidOperationException("Auth:ConnectionString must be set in appsettings.Development.json for migrations.");

        var optionsBuilder = new DbContextOptionsBuilder<AuthDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new AuthDbContext(optionsBuilder.Options);
    }
}

