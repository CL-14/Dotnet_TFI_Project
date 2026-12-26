# Design note: user accounts and roles (ASP.NET Core Identity)

Status: **proposal**, to build in semester 2, weeks 1–3 (GitHub issue #28). Written December 2026.

## 1. What is needed and why

The college's minimum technical standards require:

* login with a standard framework, **no custom authentication**;
* two roles, **Admin** and **Standard user**;
* an admin page to **create, view, update and deactivate** users;
* rules **enforced on the server** for pages and any API, not only by hiding links;
* **session expiry**, shown working in the demo.

Accounts also unlock the features that need them: favourite stops for Standard users (#14) and an
admin-only collector status page (#25).

## 2. What stays public

Every page that exists today (Home, Stops, Stop detail, Live map, Reliability, Alerts) **stays open without
an account** (story US12, #17). Logging in only adds things: favourites for Standard users, and the admin
pages for Admins. A visitor checking a bus never has to register.

## 3. Approach: start from Microsoft's own template

The Identity code comes from Microsoft's Blazor Web App template with individual accounts, not from
scratch. I generated the template with the .NET 10 SDK (10.0.115) to check what it contains:

```bash
dotnet new blazor --auth Individual --interactivity Server --all-interactive
```

What it gives, confirmed in the generated files:

* **SQLite** through Entity Framework Core: connection string `DataSource=Data/app.db;Cache=Shared`, with the
  packages `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`,
  `.Design` and `.Tools` (version 10.0.x).
* 17 account pages (login, register, password reset, two-factor and others) in `Components/Account/Pages`,
  plus a `Manage` folder for users' own settings.
* A first **EF Core migration** that creates the Identity tables.
* Session revalidation every 30 minutes (`IdentityRevalidatingAuthenticationStateProvider`), which logs a
  user out of an open page if their account changes.
* `AuthorizeRouteView` in `Routes.razor`, which enforces `[Authorize]` on pages.

What it does **not** give, and has to be added:

* **Roles.** The template calls `AddIdentityCore<ApplicationUser>()` without `.AddRoles<IdentityRole>()`.
* **An admin page** to manage users.
* **A first Admin account.**

## 4. Two databases, kept separate

| Database | Owner | Access | Contents |
| --- | --- | --- | --- |
| `collector.db` (exists) | Collector | Web reads it **read-only**, with hand-written SQL | Feed data, poll log |
| `app.db` (new) | Web app | Read and write, through **EF Core with migrations** | Users, roles, favourites |

Reasons:

* The collector keeps working exactly as now; a website bug or a migration cannot damage months of data.
* The app's own data gets proper migrations and seed data, which the standards ask for.
* Both live in the `/data` volume on the server, so `ops/backup.sh` can back up both.

## 5. Roles and the first Admin

* Roles: `Admin` and `Standard`. New accounts get `Standard`.
* At startup the app creates the two roles if they are missing. If no Admin exists, it creates one from
  two settings, **`ADMIN_EMAIL` and `ADMIN_PASSWORD`**, read from the environment (`.env` on the server).
  They are never committed; `.env.example` lists them empty.

## 6. Registration and email (decision needed)

The template sets `RequireConfirmedAccount = true` but registers `IdentityNoOpEmailSender`, which **sends no
emails**. As generated, a new user could never confirm their account. Options:

1. **Self-registration without email confirmation** (recommended for now): anyone can create a Standard
   account; the limitation is documented. A real email sender can come later.
2. **Admin-created accounts only**: no public registration at all.

## 7. Deactivating a user

Identity has no "disabled" flag, so deactivation uses **lockout**:

* deactivate: `SetLockoutEnabledAsync(user, true)`, then `SetLockoutEndDateAsync(user, <far future date>)`,
  then `UpdateSecurityStampAsync(user)` so that open sessions end at the next revalidation (within 30
  minutes);
* reactivate: `SetLockoutEndDateAsync(user, null)`.

A fixed far-future date (for example 100 years ahead) is safer than `DateTimeOffset.MaxValue`: an
ASP.NET Core issue reports an overflow exception when lockout values are too large (dotnet/aspnetcore#60181).
This must be covered by a test.

## 8. Enforcement on the server

* Admin pages: `@attribute [Authorize(Roles = "Admin")]`. Favourites: `@attribute [Authorize]`.
* `AuthorizeRouteView` (from the template) refuses those pages to anyone without the right role, whatever
  links they type.
* `AuthorizeView` hides the admin links in the menu. This is **only for tidiness**; the attribute is the real
  protection.
* Any API endpoint added later (for example CSV export) uses `.RequireAuthorization(...)`.

## 9. Session expiry

The login cookie gets an explicit lifetime with `ConfigureApplicationCookie` (`ExpireTimeSpan` with sliding
expiration), set from configuration. For the demo, a short value (for example 2 minutes) in development
settings shows a user being sent back to the login page.

## 10. Things that will break if forgotten

1. **Global interactivity.** This app makes every page interactive (`InteractiveServer` in `App.razor`).
   The account pages must **not** be interactive, because signing in sets a cookie, which needs a normal
   HTTP request. The template handles this, and the same pattern must be copied:
   * `App.razor` picks the render mode with `HttpContext.AcceptsInteractiveRouting() ? InteractiveServer : null`;
   * `Components/Account/Pages/_Imports.razor` has `@attribute [ExcludeFromInteractiveRouting]`.
2. **Data Protection keys in Docker.** The login cookie is encrypted with keys that ASP.NET Core keeps on
   disk. Inside a container they are lost on every rebuild, which would **log everyone out on each
   deployment**. Microsoft's guidance is to keep them in a Docker volume: `PersistKeysToFileSystem` pointing
   into `/data`, plus `SetApplicationName`. On Linux the keys are then stored unencrypted, protected only by
   file permissions; this is acceptable here and will be documented.
3. **Cloudflare Access.** While the site is private, visitors log in twice (Cloudflare's email code, then the
   app). This goes away when the site becomes public.

## 11. Build plan: four small pull requests

1. Identity from the template, `app.db`, first migration; login, register and logout work; render-mode fix.
2. Roles, seeding of roles and the first Admin, and an empty Admin page protected by `[Authorize(Roles = "Admin")]`.
3. User management page: list users, create a user, change role, deactivate and reactivate.
4. Cookie lifetime from configuration, Data Protection keys in the `/data` volume, `app.db` added to backups,
   README updated.

Tests: unit tests for seeding and deactivation (including the lockout date), and Playwright tests for login,
access denied and session expiry in week 8.

## 12. Open questions

* Self-registration without email confirmation, or admin-created accounts only? (section 6)
* Session length in production: 30 minutes sliding, or longer?

## Sources

* Microsoft Blazor Web App template, generated locally with .NET SDK 10.0.115 (`dotnet new blazor --auth
  Individual --interactivity Server --all-interactive`), inspected on 26 December 2026.
* Microsoft Learn, *ASP.NET Core Blazor authentication and authorization*:
  https://learn.microsoft.com/aspnet/core/blazor/security
* Microsoft Learn, *Key storage providers in ASP.NET Core* (Data Protection in Docker):
  https://learn.microsoft.com/aspnet/core/security/data-protection/implementation/key-storage-providers
* Microsoft Learn, `UserManager<TUser>.SetLockoutEndDateAsync`:
  https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.usermanager-1.setlockoutenddateasync
* dotnet/aspnetcore issue #60181 (overflow with very large lockout values):
  https://github.com/dotnet/aspnetcore/issues/60181
