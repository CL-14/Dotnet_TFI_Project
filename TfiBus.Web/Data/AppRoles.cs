namespace TfiBus.Web.Data;

// The two roles, as constants, so a typo becomes a compile error instead of a silently broken check.
// (Called AppRoles rather than Roles because <AuthorizeView> already has a parameter named Roles.)
public static class AppRoles
{
    // Manages accounts and approves contributions. Created from ADMIN_EMAIL at start-up.
    public const string Admin = "Admin";

    // Anyone who registers: can submit missed-bus reports. The "Standard user" of the college standards.
    public const string Contributor = "Contributor";

    public static readonly string[] All = [Admin, Contributor];
}
