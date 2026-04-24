using FluentResults;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

public interface ILdapService
{
    Task<Result> ValidateCredentialsAsync(string username, string password);
}

