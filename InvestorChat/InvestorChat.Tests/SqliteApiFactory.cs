using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

namespace InvestorChat.Tests;

public sealed class SqliteApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string[] SettingNames =
    [
        "ASPNETCORE_ENVIRONMENT",
        "ConnectionStrings__DefaultConnection",
        "Database__Path",
        "Jwt__Key",
        "Jwt__Issuer",
        "Jwt__Audience",
        "PortfolioHubSso__SharedSecret"
    ];

    internal const string PortfolioHubSsoSecret = "test-portfolio-hub-sso-secret-with-at-least-thirty-two-bytes";
    private readonly Dictionary<string, string?> _originalSettings = SettingNames.ToDictionary(name => name, Environment.GetEnvironmentVariable);
    private readonly SqliteConnection _connection = new("Data Source=InvestorChatTests;Mode=Memory;Cache=Shared");

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _connection.ConnectionString);
        Environment.SetEnvironmentVariable("Database__Path", null);
        Environment.SetEnvironmentVariable("Jwt__Key", "test-only-key-with-more-than-thirty-two-bytes");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "InvestorChat.Tests");
        Environment.SetEnvironmentVariable("Jwt__Audience", "InvestorChat.Tests");
        Environment.SetEnvironmentVariable("PortfolioHubSso__SharedSecret", PortfolioHubSsoSecret);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
        foreach (var setting in _originalSettings)
        {
            Environment.SetEnvironmentVariable(setting.Key, setting.Value);
        }
    }
}
