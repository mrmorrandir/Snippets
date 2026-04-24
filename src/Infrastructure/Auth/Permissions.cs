namespace GearNexus.DeviationReleases.Infrastructure.Auth;

/// <summary>
/// Defines all permission constants used for authorization.
/// These values must match the Right.Name seed values in AuthDbContext.
/// </summary>
public static class Permissions
{
    public const string DeviationManualCreate = "deviation.manual.create";
    public const string DeviationManualViewOwn = "deviation.manual.view_own";
    public const string DeviationViewAll = "deviation.view_all";
    public const string DeviationReviewSmall = "deviation.review.small";
    public const string DeviationReviewCritical = "deviation.review.critical";
    public const string DashboardView = "dashboard.view";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string SettingsManage = "settings.manage";
}

