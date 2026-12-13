using Base.Accounts;
using Base.Core;
using Base.Data;
using Base.Service;
using Base.Ui;
using Base.Web;
using Base.Web.Settings;

namespace Purchases;

/// <summary>
/// The app's own part of an app on 1.0: its definition (id, name, roles with their permissions, migrations) and the four calls of the base. Everything else (the data sources,
/// the accounts, the door, the guard, the headers, the texts and files) is the base's.
/// </summary>
public static class PurchasesHost
{
    public const string AppIdValue = "purchases";

    public static MigrationSet Migrations => MigrationSet.FromAssembly(typeof(PurchasesHost).Assembly, "purchases");

    /// <summary>The app's definition. The roles and their permissions are the one table of SEC-03; the role "admin" holds every permission and names none.</summary>
    public static BaseAppOptions Options => new(AppIdValue, "Anschaffungen", typeof(PurchasesHost).Assembly)
    {
        Migrations = [Migrations],
        Description = new Localized("The household's list of things to buy: rooms, offers to compare, one picked, and what it all costs.", "Die Anschaffungsliste des Haushalts: Räume, Angebote zum Vergleichen, eines ausgesucht, und was alles kostet."),
        Icon = "bookmark",
        // the menu: the overview (the things, the sums), and the settings at the foot; the rooms are an area of the settings
        Places =
        [
            new("/", "nav.overview", "list", "items.read", Also: ["/things"]),
            new("/settings", "settings.title", "sliders", Permissions.Session, Foot: true),
            new("/settings/rooms", "rooms.title", "grid", "items.write", SettingsGroup: "settings.group.app", SubKey: "rooms.sub"),
        ],
        Roles =
        [
            new(Roles.Admin, new Localized("Administrator", "Administration")),
            new("member", new Localized("Member", "Mitglied"), ["items.read", "items.write"]),
            new("viewer", new Localized("Viewer", "Leser"), ["items.read"]),
        ],
    };

    /// <summary>
    /// Makes the app. The connection string comes from the setting BASE_DB. <paramref name="configure"/> lets a test change the host (for example the test server); <paramref name="options"/> lets it
    /// change the app's definition (a place of the menu that only some roles may open).
    /// </summary>
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null, Func<BaseAppOptions, BaseAppOptions>? options = null)
    {
        var builder = WebApplication.CreateSlimBuilder(args);
        configure?.Invoke(builder);
        var definition = options is null ? Options : options(Options);
        builder.AddBase(definition);
        var app = builder.Build();
        app.UseBase();
        app.MapBase();
        return app;
    }

    /// <summary>Brings the schema up to date, writes the setup code to the log while there is no account, then starts.</summary>
    public static async Task StartAsync(WebApplication app)
    {
        await app.StartBaseAsync();
        await app.StartAsync();
    }
}

public static class PurchasesProgram
{
    public static async Task Main(string[] args)
    {
        // two helpers for scripts/measure.sh, throwaway data only: a person with a real password hash and known one-time codes, and the code of the moment for a made-up secret
        if (args is ["seed-person", var name, var password, var secret, var recoveryPrefix, var count]) { await PurchasesTools.SeedPersonAsync(name, password, secret, recoveryPrefix, int.Parse(count)); return; }
        if (args is ["code", var key]) { Console.WriteLine(PurchasesTools.CodeNow(key)); return; }

        var app = PurchasesHost.Build(args);
        await PurchasesHost.StartAsync(app);
        await app.WaitForShutdownAsync();
    }
}

/// <summary>
/// What scripts/measure.sh needs to sign in for real: a person whose password is hashed by the base's own hasher, a made-up authenticator secret, and many one-time recovery
/// codes (a code of the app works once per 30 seconds, so a measurement of twenty sign-ins could not use it). Never a real person: the values come from the script.
/// </summary>
internal static class PurchasesTools
{
    public static async Task SeedPersonAsync(string name, string password, string secret, string recoveryPrefix, int count)
    {
        var app = PurchasesHost.Build([]);
        await app.StartBaseAsync();
        var users = app.Services.GetRequiredService<UserStore>();
        var hasher = app.Services.GetRequiredService<PasswordHasher>();
        var codes = Enumerable.Range(1, count).Select(i => RecoveryCodes.Hash($"{recoveryPrefix}-{i:0000}"));
        await users.CreateAsync(name, await hasher.HashAsync(password), secret, confirmed: true, codes, [Roles.Admin], replacePending: false);
    }

    public static string CodeNow(string secret) => Totp.Hotp(Base32.Decode(secret), TimeProvider.System.GetUtcNow().ToUnixTimeSeconds() / Totp.StepSeconds);
}
