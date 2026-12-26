using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TfiBus.Web.Data;

namespace TfiBus.Web.Components.Account;

// Adapted from Microsoft's Blazor Identity template.
// Interactive pages stay connected to the server for a long time, so the login is checked again every
// 30 minutes while a page is open. If the account was changed in the meantime (for example deactivated
// by the admin, which changes its "security stamp"), the user is treated as logged out.
internal sealed class IdentityRevalidatingAuthenticationStateProvider(
        ILoggerFactory loggerFactory,
        IServiceScopeFactory scopeFactory,
        IOptions<IdentityOptions> options)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    protected override TimeSpan RevalidationInterval => TimeSpan.FromMinutes(30);

    protected override async Task<bool> ValidateAuthenticationStateAsync(
        AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        // A new scope gives a fresh UserManager, so the account is read from the database again,
        // not from anything cached since the user logged in.
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        UserManager<ApplicationUser> userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        return await ValidateSecurityStampAsync(userManager, authenticationState.User);
    }

    private async Task<bool> ValidateSecurityStampAsync(UserManager<ApplicationUser> userManager, ClaimsPrincipal principal)
    {
        ApplicationUser? user = await userManager.GetUserAsync(principal);
        if (user is null)
        {
            // The account no longer exists.
            return false;
        }

        if (!userManager.SupportsUserSecurityStamp)
        {
            return true;
        }

        // The stamp saved in the login cookie must still match the one in the database.
        string? principalStamp = principal.FindFirstValue(options.Value.ClaimsIdentity.SecurityStampClaimType);
        string userStamp = await userManager.GetSecurityStampAsync(user);
        return principalStamp == userStamp;
    }
}
