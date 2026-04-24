using System.Security.Claims;
using FluentResults;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

public interface IUserAuthorizationService
{
    Task<Result<IReadOnlyList<Claim>>> GetClaimsAsync(string username);
}

