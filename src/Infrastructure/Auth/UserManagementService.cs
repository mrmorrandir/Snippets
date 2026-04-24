using FluentResults;
using GearNexus.DeviationReleases.Infrastructure.Contexts;
using GearNexus.DeviationReleases.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

public class UserManagementService : IUserManagementService
{
    private readonly IDbContextFactory<AuthDbContext> _contextFactory;

    public UserManagementService(IDbContextFactory<AuthDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Result<IReadOnlyList<User>>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        var contextResult = await Result.Try(() => _contextFactory.CreateDbContextAsync(cancellationToken));
        if (contextResult.IsFailed)
            return contextResult.ToResult();
        await using var context = contextResult.Value;

        var queryResult = await Result.Try(() => context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .OrderBy(u => u.Username)
            .ToListAsync(cancellationToken));

        return queryResult.Map(l => (IReadOnlyList<User>)l);
    }

    public async Task<Result<User?>> GetUserByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var contextResult = await Result.Try(() => _contextFactory.CreateDbContextAsync(cancellationToken));
        if (contextResult.IsFailed)
            return contextResult.ToResult();
        await using var context = contextResult.Value;

        return await Result.Try(() => context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken));
    }

    public async Task<Result<IReadOnlyList<Role>>> GetAllRolesAsync(CancellationToken cancellationToken = default)
    {
        var contextResult = await Result.Try(() => _contextFactory.CreateDbContextAsync(cancellationToken));
        if (contextResult.IsFailed)
            return contextResult.ToResult();
        await using var context = contextResult.Value;

        var queryResult = await Result.Try(() => context.Roles
            .OrderBy(r => r.Id)
            .ToListAsync(cancellationToken));

        return queryResult.Map<IReadOnlyList<Role>>(l => l);
    }

    public async Task<Result> CreateUserAsync(string username, string displayName, IEnumerable<int> roleIds, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username))
            return new Error("Username is required.");

        var contextResult = await Result.Try(() => _contextFactory.CreateDbContextAsync(cancellationToken));
        if (contextResult.IsFailed)
            return contextResult.ToResult();
        await using var context = contextResult.Value;

        var existsResult = await Result.Try(() => context.Users.AnyAsync(u => u.Username == username, cancellationToken));
        if (existsResult.IsFailed)
            return existsResult.ToResult();
        if (existsResult.Value)
            return new Error($"A user with the username '{username}' already exists.");

        var selectedRoleIds = roleIds.ToList();
        var rolesResult = await Result.Try(() => context.Roles
            .Where(r => selectedRoleIds.Contains(r.Id))
            .ToListAsync(cancellationToken));
        if (rolesResult.IsFailed)
            return rolesResult.ToResult();

        var user = new User
        {
            Username = username.Trim().ToLowerInvariant(),
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? username : displayName.Trim(),
            IsActive = true
        };

        context.Users.Add(user);
        var saveUserResult = (await Result.Try(() => context.SaveChangesAsync(cancellationToken))).ToResult();
        if (saveUserResult.IsFailed)
            return saveUserResult;

        foreach (var role in rolesResult.Value)
            context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });

        return (await Result.Try(() => context.SaveChangesAsync(cancellationToken))).ToResult();
    }

    public async Task<Result> UpdateUserAsync(int id, string displayName, bool isActive, IEnumerable<int> roleIds, CancellationToken cancellationToken = default)
    {
        var contextResult = await Result.Try(() => _contextFactory.CreateDbContextAsync(cancellationToken));
        if (contextResult.IsFailed)
            return contextResult.ToResult();
        await using var context = contextResult.Value;

        var userResult = await Result.Try(() => context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken));
        if (userResult.IsFailed)
            return userResult.ToResult();

        var user = userResult.Value;
        if (user is null)
            return new Error("User not found.").WithMetadata(nameof(id), id);

        user.DisplayName = string.IsNullOrWhiteSpace(displayName) ? user.Username : displayName.Trim();
        user.IsActive = isActive;
        user.SecurityStamp = Guid.NewGuid().ToString();

        var selectedRoleIds = roleIds.ToList();
        context.UserRoles.RemoveRange(user.UserRoles);

        var rolesResult = await Result.Try(() => context.Roles
            .Where(r => selectedRoleIds.Contains(r.Id))
            .ToListAsync(cancellationToken));
        if (rolesResult.IsFailed)
            return rolesResult.ToResult();

        foreach (var role in rolesResult.Value)
            context.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });

        return (await Result.Try(() => context.SaveChangesAsync(cancellationToken))).ToResult();
    }
}

