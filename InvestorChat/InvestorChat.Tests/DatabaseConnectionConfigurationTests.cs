using InvestorChat.Infrastructure;
using InvestorChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace InvestorChat.Tests;

public sealed class DatabaseConnectionConfigurationTests
{
    [Theory]
    [InlineData("ConnectionStrings:DefaultConnection")]
    [InlineData("DATABASE_URL")]
    public void AddInfrastructure_ConvertsRenderPostgresUrlToNpgsqlConnectionString(string connectionSetting)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [connectionSetting] = "postgres://deploy%40user:p%40ss%3Aword@internal-host:5432/investorchat",
                ["Jwt:Key"] = "test-only-key-with-more-than-thirty-two-bytes",
                ["Jwt:Issuer"] = "InvestorChat.Tests",
                ["Jwt:Audience"] = "InvestorChat.Tests"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var connection = new NpgsqlConnectionStringBuilder(dbContext.Database.GetDbConnection().ConnectionString);

        Assert.Equal("internal-host", connection.Host);
        Assert.Equal(5432, connection.Port);
        Assert.Equal("investorchat", connection.Database);
        Assert.Equal("deploy@user", connection.Username);
        Assert.Equal("p@ss:word", connection.Password);
        Assert.Equal(SslMode.Require, connection.SslMode);
    }
}
