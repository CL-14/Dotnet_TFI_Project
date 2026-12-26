using TfiBus.Web.Components;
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

WebApplication app = builder.Build();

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

app.Run();
