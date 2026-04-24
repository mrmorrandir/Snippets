using System.Security.Claims;
using FluentResults;
using GearNexus.DeviationReleases.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

public class UserAuthorizationService : IUserAuthorizationService
{
    private readonly IDbContextFactory<AuthDbContext> _contextFactory;

    public UserAuthorizationService(IDbContextFactory<AuthDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Result<IReadOnlyList<Claim>>> GetClaimsAsync(string username)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var user = await context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RoleRights)
                        .ThenInclude(rr => rr.Right)
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user is null)
            return new Error($"User '{username}' is not registered in the system.");

        if (!user.IsActive)
            return new Error($"User '{username}' account is deactivated.");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new("displayName", user.DisplayName),
            new("security_stamp", user.SecurityStamp)
        };

        var roles = user.UserRoles.Select(ur => ur.Role).ToList();
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role.Name));

        var rights = roles
            .SelectMany(r => r.RoleRights)
            .Select(rr => rr.Right.Name)
            .Distinct();

        foreach (var right in rights)
            claims.Add(new Claim("permission", right));

        return Result.Ok<IReadOnlyList<Claim>>(claims);
    }
}


