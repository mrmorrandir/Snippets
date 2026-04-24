using System.Security.Claims;
using GearNexus.DeviationReleases.Infrastructure.Contexts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace GearNexus.DeviationReleases.API.Common;

internal static class SecurityStampValidator
{
    private const string _lastValidatedKey = "security_stamp_validated_at";

    /// <summary>
    /// Returns a cookie validation handler that periodically checks whether the
    /// security stamp stored in the cookie still matches the value in the database.
    /// When a mismatch is detected the principal is rejected and the cookie is cleared,
    /// forcing the user to log in again.
    /// </summary>
    /// <param name="interval">How often the database is consulted per session.</param>
    internal static Func<CookieValidatePrincipalContext, Task> CreateHandler(TimeSpan interval) =>
        async ctx =>
        {
            ctx.Properties.Items.TryGetValue(_lastValidatedKey, out var lastValidatedStr);

            var isFirstValidation = lastValidatedStr is null;
            var intervalElapsed = !isFirstValidation
                && DateTimeOffset.TryParse((string?)lastValidatedStr, out var lastValidated)
                && (DateTimeOffset.UtcNow - lastValidated) > interval;

            if (!isFirstValidation && !intervalElapsed)
                return;

            var stampInCookie = ctx.Principal?.FindFirstValue("security_stamp");
            var username = ctx.Principal?.FindFirstValue(ClaimTypes.Name);

            // Old cookies (issued before this feature was deployed) have no stamp claim.
            // Reject them to force a fresh login.
            if (string.IsNullOrEmpty(stampInCookie) || string.IsNullOrEmpty(username))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var contextFactory = ctx.HttpContext.RequestServices
                .GetRequiredService<IDbContextFactory<AuthDbContext>>();

            await using var dbContext = await contextFactory.CreateDbContextAsync();
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Username == username);

            var isValid = user is not null
                && user.IsActive
                && user.SecurityStamp == stampInCookie;

            if (!isValid)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            // Stamp is still valid — record the time so the next check is deferred.
            ctx.Properties.Items[_lastValidatedKey] = DateTimeOffset.UtcNow.ToString("O");
            ctx.ShouldRenew = true;
        };
}



