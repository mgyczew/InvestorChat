using InvestorChat.Infrastructure;
using InvestorChat.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace InvestorChat.Tests;

public sealed class DatabaseConnectionConfigurationTests
{
    [Fact]
    public async Task AddInfrastructure_UsesSqliteAndAppliesMigrationsByDefault()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"investorchat-{Guid.NewGuid():N}.db");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Path"] = databasePath,
                ["Jwt:Key"] = "test-only-key-with-more-than-thirty-two-bytes",
                ["Jwt:Issuer"] = "InvestorChat.Tests",
                ["Jwt:Audience"] = "InvestorChat.Tests"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);

        try
        {
            await using var provider = services.BuildServiceProvider();
            await provider.MigrateDatabaseAsync();
            await using var scope = provider.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            Assert.Equal("Microsoft.EntityFrameworkCore.Sqlite", dbContext.Database.ProviderName);
            Assert.True(await dbContext.Database.CanConnectAsync());
            Assert.Empty(await dbContext.Users.ToListAsync());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }
}
