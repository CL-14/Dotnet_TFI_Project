using Microsoft.AspNetCore.Components;

namespace TfiBus.Web.Components.Account;

// Adapted from Microsoft's Blazor Identity template.
// Helps the account pages send the browser to another page after a form is submitted (for example
// back to where the user was before logging in), and can pass a one-off status message in a cookie.
internal sealed class IdentityRedirectManager(NavigationManager navigationManager)
{
    public const string StatusCookieName = "Identity.StatusMessage";

    // The status message cookie only lives for 5 seconds: long enough to survive one redirect.
    private static readonly CookieBuilder StatusCookieBuilder = new()
    {
        SameSite = SameSiteMode.Strict,
        HttpOnly = true,
        IsEssential = true,
        MaxAge = TimeSpan.FromSeconds(5),
    };

    public void RedirectTo(string? uri)
    {
        uri ??= "";

        // Prevents an "open redirect": a link like /Account/Login?returnUrl=https://evil.example must not
        // send the user to another website after logging in. Only addresses inside this site are allowed.
        if (!Uri.IsWellFormedUriString(uri, UriKind.Relative) || uri.StartsWith("//", StringComparison.Ordinal))
        {
            // A full address is turned into one relative to this site. Microsoft's template does this
            // with ToBaseRelativePath alone, which throws an exception (a 500 error page) when the
            // address belongs to another site; here that case goes to the home page instead.
            Uri absolute = navigationManager.ToAbsoluteUri(uri);
            Uri baseUri = new Uri(navigationManager.BaseUri);
            uri = baseUri.IsBaseOf(absolute) ? navigationManager.ToBaseRelativePath(absolute.ToString()) : "";
        }

        navigationManager.NavigateTo(uri);
    }

    public void RedirectToWithStatus(string uri, string message, HttpContext context)
    {
        context.Response.Cookies.Append(StatusCookieName, message, StatusCookieBuilder.Build(context));
        RedirectTo(uri);
    }
}
