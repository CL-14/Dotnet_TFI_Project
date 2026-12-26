using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TfiBus.Web.Components;
using TfiBus.Web.Components.Account;
using TfiBus.Web.Data;
using TfiBus.Core;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// The path comes from configuration, so the same code works on your laptop and on boxy.
string dbPath = builder.Configuration["Collector:DatabasePath"] ?? "collector.db";
builder.Services.AddSingleton(new CollectorReader(dbPath));

// The static schedule files are loaded once when the site starts and shared by every page.
string stopsPath = builder.Configuration["Gtfs:StopsPath"] ?? "GTFS_Realtime/stops.txt";
builder.Services.AddSingleton(BusLogic.BuildStopLookup(stopsPath));

string routesPath = builder.Configuration["Gtfs:RoutesPath"] ?? "GTFS_Realtime/routes.txt";
builder.Services.AddSingleton(BusLogic.LoadRoutes(routesPath));

// An in-memory cache (IMemoryCache): pages can keep a result for a while instead of asking the
// database again. The Reliability page uses it, because its figures only change once a day.
builder.Services.AddMemoryCache();

// Blazor: pages are rendered on the server and kept interactive over a live connection.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// ---- Contributor accounts (ASP.NET Core Identity). Design: docs/identity-design.md ----

// The website's own database, app.db (separate from the collector's database). On the server the path
// comes from docker-compose.yml, so the file sits in the backed-up /data folder.
string appDbConnection = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=app.db";
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(appDbConnection));

// Identity's login cookie. AddIdentityCookies registers the cookie that remembers a logged-in user.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

// The Identity services themselves: UserManager (create and change accounts), SignInManager
// (log in and out), and EF Core as the place where accounts are stored.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // No email confirmation: the app cannot send emails yet (docs/identity-design.md, section 6).
        options.SignIn.RequireConfirmedAccount = false;
        // Matches the "at least 8 characters" rule on the register page. Identity's other default rules
        // (a digit, an upper-case and a lower-case letter, and a symbol) stay on.
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

// Lets Blazor pages know who is logged in (the [Authorize] attribute, <AuthorizeView> in the menu).
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

WebApplication app = builder.Build();

// Creates app.db, or updates its tables, by applying any migrations that have not run yet. Doing it at
// start-up means a deployment needs no extra command. A scope is needed because the database context is
// a "scoped" service: normally one is created per request.
using (IServiceScope scope = app.Services.CreateScope())
{
    ApplicationDbContext db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
}

// Outside development, an unexpected error shows the friendly /Error page instead of details.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// No UseHttpsRedirection or UseHsts here, on purpose: in production, Cloudflare handles HTTPS and
// passes requests to this app over plain HTTP inside Docker (http://web:8080). The app never sees an
// HTTPS request, so both would do nothing except log "Failed to determine the https port" warnings.

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// The log-out endpoint used by the menu (Components/Account/IdentityEndpoints.cs).
app.MapAccountEndpoints();

app.Run();
