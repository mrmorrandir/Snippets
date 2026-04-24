using GearNexus.DeviationReleases.Infrastructure.Contexts;
using GearNexus.DeviationReleases.Infrastructure.Entities;
using GearNexus.DeviationReleases.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

public class AdminBootstrapService
{
    private readonly IDbContextFactory<AuthDbContext> _contextFactory;
    private readonly ILogger<AdminBootstrapService> _logger;
    private readonly BootstrapOptions _options;

    public AdminBootstrapService(
        IDbContextFactory<AuthDbContext> contextFactory,
        ILogger<AdminBootstrapService> logger,
        IOptions<BootstrapOptions> options)
    {
        _contextFactory = contextFactory;
        _logger = logger;
        _options = options.Value;
    }

    public async Task EnsureAdminUserAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var hasUsers = await context.Users.AnyAsync();
        if (hasUsers)
            return;

        _logger.LogInformation("No users found — bootstrapping admin user '{Username}'", _options.Username);

        var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Administrator");
        if (adminRole is null)
        {
            _logger.LogError("Administrator role not found in database. Ensure migrations have been applied.");
            return;
        }

        var adminUser = new User
        {
            Username = _options.Username,
            DisplayName = _options.Username,
            IsActive = true
        };

        context.Users.Add(adminUser);
        await context.SaveChangesAsync();

        context.UserRoles.Add(new UserRole { UserId = adminUser.Id, RoleId = adminRole.Id });
        await context.SaveChangesAsync();

        _logger.LogInformation("Admin user '{Username}' created successfully", _options.Username);
    }
}

