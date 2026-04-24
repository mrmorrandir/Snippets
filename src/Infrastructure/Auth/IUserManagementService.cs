using FluentResults;
using GearNexus.DeviationReleases.Infrastructure.Entities;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

/// <summary>
/// Provides operations for managing users and their role assignments.
/// </summary>
public interface IUserManagementService
{
    Task<Result<IReadOnlyList<User>>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task<Result<User?>> GetUserByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<Role>>> GetAllRolesAsync(CancellationToken cancellationToken = default);
    Task<Result> CreateUserAsync(string username, string displayName, IEnumerable<int> roleIds, CancellationToken cancellationToken = default);
    Task<Result> UpdateUserAsync(int id, string displayName, bool isActive, IEnumerable<int> roleIds, CancellationToken cancellationToken = default);
}
