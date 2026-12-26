using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using TfiBus.Web.Data;

namespace TfiBus.Web.Components.Account;

// Endpoints that are plain HTTP requests rather than pages.
internal static class IdentityEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Logging out removes the login cookie, which a Blazor page cannot do over its live connection,
        // so the menu's "Log out" button posts a small form here instead.
        endpoints.MapPost("/Account/Logout", async (
            HttpContext context,
            IAntiforgery antiforgery,
            SignInManager<ApplicationUser> signInManager) =>
        {
            // The antiforgery check is done by hand: minimal APIs only check it automatically when the
            // endpoint reads form fields, and this one reads none. Without it, any other website could
            // log our users out by posting a form to this address (cross-site request forgery).
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                return Results.BadRequest();
            }

            await signInManager.SignOutAsync();
            return Results.LocalRedirect("~/");
        });
    }
}
