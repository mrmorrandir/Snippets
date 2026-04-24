using System.Security.Authentication;
using FluentResults;
using GearNexus.DeviationReleases.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Novell.Directory.Ldap;

namespace GearNexus.DeviationReleases.Infrastructure.Auth;

public class LdapService : ILdapService
{
    private readonly ILogger<LdapService> _logger;
    private readonly LdapOptions _options;

    public LdapService(ILogger<LdapService> logger, IOptions<LdapOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task<Result> ValidateCredentialsAsync(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username))
            return new Error("Username is required.");
        if (string.IsNullOrWhiteSpace(password))
            return new Error("Password is required.");

        var bindDn = $"{_options.Domain}\\{username}";

        var connectionOptions = new LdapConnectionOptions()
            .UseSsl()
            .ConfigureSslProtocols(SslProtocols.Tls12)
            .ConfigureRemoteCertificateValidationCallback((_, _, _, _) => true);

        using var connection = new LdapConnection(connectionOptions);

        var connectResult = await Result.Try(() => connection.ConnectAsync(_options.Host, _options.Port));
        if (connectResult.IsFailed)
        {
            var exception = (connectResult.Errors.FirstOrDefault() as ExceptionalError)?.Exception;
            _logger.LogError(exception, "Failed to connect to LDAP server {Host}:{Port}", _options.Host, _options.Port);
            return new Error("Failed to connect to the authentication server.").CausedBy(exception!);
        }

        var bindResult = await Result.Try(() => connection.BindAsync(bindDn, password));
        if (bindResult.IsFailed)
        {
            var exception = (bindResult.Errors.FirstOrDefault() as ExceptionalError)?.Exception;
            _logger.LogWarning(exception, "Failed LDAP bind for user {Username}", username);
            return new Error("Invalid username or password.");
        }

        return Result.Ok();
    }
}

