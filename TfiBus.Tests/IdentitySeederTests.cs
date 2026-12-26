using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TfiBus.Web.Data;

namespace TfiBus.Tests;

// Tests the start-up seeder against a real SQLite database that only exists in memory, with the real
// migration and the same Identity settings as the website (IdentitySetup.ConfigureOptions).
public class IdentitySeederTests : IDisposable
{
    private const string AdminEmail = "admin@example.com";
    private const string GoodPassword = "Ghost-Bus-2026";

    // An in-memory SQLite database lives only while its connection is open, so the test keeps one open.
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _services;
    private readonly IServiceScope _scope;
    private readonly ILogger _logger = NullLogger.Instance;

    public IdentitySeederTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        // The same registrations as Program.cs, minus the cookies and pages.
        ServiceCollection services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connection));
        services.AddIdentityCore<ApplicationUser>(IdentitySetup.ConfigureOptions)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        _services = services.BuildServiceProvider();
        _scope = _services.CreateScope();

        // Applying the real migration also checks that it still matches the C# model.
        _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.Migrate();
    }

    private UserManager<ApplicationUser> Users => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    private RoleManager<IdentityRole> Roles => _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    private Task Seed(string? email, string? password) =>
        IdentitySeeder.SeedAsync(Roles, Users, email, password, _logger);

    [Fact]
    public async Task Creates_both_roles_and_a_new_admin()
    {
        await Seed(AdminEmail, GoodPassword);

        Assert.True(await Roles.RoleExistsAsync(AppRoles.Admin));
        Assert.True(await Roles.RoleExistsAsync(AppRoles.Contributor));
        ApplicationUser? admin = await Users.FindByEmailAsync(AdminEmail);
        Assert.NotNull(admin);
        Assert.True(await Users.IsInRoleAsync(admin, AppRoles.Admin));
        Assert.True(await Users.CheckPasswordAsync(admin, GoodPassword));
    }

    [Fact]
    public async Task Promotes_an_existing_account_without_changing_its_password()
    {
        // Someone registered on the site first, with their own password.
        ApplicationUser existing = new ApplicationUser { UserName = AdminEmail, Email = AdminEmail };
        await Users.CreateAsync(existing, "Their-Own-Pass1");

        await Seed(AdminEmail, GoodPassword);

        ApplicationUser? admin = await Users.FindByEmailAsync(AdminEmail);
        Assert.NotNull(admin);
        Assert.True(await Users.IsInRoleAsync(admin, AppRoles.Admin));
        Assert.True(await Users.CheckPasswordAsync(admin, "Their-Own-Pass1"));
        Assert.False(await Users.CheckPasswordAsync(admin, GoodPassword));
    }

    [Fact]
    public async Task Without_ADMIN_EMAIL_only_the_roles_are_created()
    {
        await Seed(null, null);

        Assert.True(await Roles.RoleExistsAsync(AppRoles.Admin));
        Assert.Empty(Users.Users);
    }

    [Fact]
    public async Task A_password_that_breaks_the_rules_creates_no_account_and_does_not_throw()
    {
        // No exception: the site must still start (see the comment in IdentitySeeder).
        await Seed(AdminEmail, "weak");

        Assert.Null(await Users.FindByEmailAsync(AdminEmail));
    }

    [Fact]
    public async Task Running_twice_changes_nothing_the_second_time()
    {
        await Seed(AdminEmail, GoodPassword);
        await Seed(AdminEmail, GoodPassword);

        Assert.Equal(2, Roles.Roles.Count());
        Assert.Single(Users.Users);
        ApplicationUser? admin = await Users.FindByEmailAsync(AdminEmail);
        Assert.NotNull(admin);
        Assert.Single(await Users.GetRolesAsync(admin));
    }

    public void Dispose()
    {
        _scope.Dispose();
        _services.Dispose();
        _connection.Dispose();
    }
}
