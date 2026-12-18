using TfiBus.Collector;
using TfiBus.Core;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

// The factory (the part after =>) tells the host how to build the list of FeedClients:
// one per NTA API key. The primary key is required; the secondary key is optional, and when it is
// set the collector can poll twice as often (the NTA limit is one request per minute per key).
builder.Services.AddSingleton<List<FeedClient>>(services =>
{
    // Environment variables are exposed through configuration, so this reads TFI_API_KEY
    // and TFI_SECONDARY_API_KEY from the environment or the .env file passed in by Docker.
    string apiKey = builder.Configuration["TFI_API_KEY"] ?? "";
    string secondaryApiKey = builder.Configuration["TFI_SECONDARY_API_KEY"] ?? "";

    // The collector runs for months, so connections are renewed every 5 minutes
    // instead of living forever (this picks up DNS changes).
    SocketsHttpHandler handler = new SocketsHttpHandler
    { PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    };

    // The trip-updates feed is about 5 MB, so allow 30 seconds before giving up.
    // One HttpClient is shared by both FeedClients: the key is sent per request, not per client.
    HttpClient http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };

    // Throws a clear error at startup if the primary key is missing: better than failing on every poll.
    List<FeedClient> clients = new List<FeedClient> { new FeedClient(http, apiKey) };

    // The secondary key is only used if it is actually set; an empty value just means "one key".
    if (!string.IsNullOrWhiteSpace(secondaryApiKey))
    {
        clients.Add(new FeedClient(http, secondaryApiKey));
    }
    return clients;
});

builder.Services.AddSingleton<CollectorDatabase>(services =>
{
    string path = builder.Configuration["Collector:DatabasePath"] ?? "collector.db";
    return new CollectorDatabase(path);
});


builder.Services.AddSingleton<HealthcheckPinger>(services =>
{
    // Null when HEALTHCHECK_URL is not set; the pinger then does nothing.
    string? url = builder.Configuration["HEALTHCHECK_URL"];
    HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    return new HealthcheckPinger(http, url);
});

builder.Services.AddHostedService<Worker>();

IHost host = builder.Build();
host.Run();
