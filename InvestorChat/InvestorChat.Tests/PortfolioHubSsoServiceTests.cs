using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InvestorChat.Application.Persistence;
using InvestorChat.Application.Security;
using InvestorChat.Domain.Entities;
using InvestorChat.Server.Services;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace InvestorChat.Tests;

public sealed class PortfolioHubSsoServiceTests
{
    private const string Secret = "portfolio-hub-sso-test-secret-with-at-least-thirty-two-bytes";

    [Fact]
    public async Task ValidTicketProducesOneTimeExchangeCodeAndApplicationToken()
    {
        var user = new UserAccount { Id = 7, UserName = "DemoAccount", Email = "demo@example.test" };
        var service = CreateService(user);
        var ticket = CreateTicket(Secret, "TestUser", "investor-chat");

        var consume = await service.ConsumeTicketAsync(ticket, CancellationToken.None);
        Assert.Equal(SsoOperationStatus.Success, consume.Status);
        Assert.NotNull(consume.Code);

        var replay = await service.ConsumeTicketAsync(ticket, CancellationToken.None);
        Assert.Equal(SsoOperationStatus.Invalid, replay.Status);

        var exchange = await service.ExchangeCodeAsync(consume.Code, CancellationToken.None);
        Assert.Equal(SsoOperationStatus.Success, exchange.Status);
        Assert.True(exchange.Authentication?.Success);
        Assert.Equal("test-jwt", exchange.Authentication?.Token);
        Assert.Equal("DemoAccount", exchange.Authentication?.UserName);

        var codeReplay = await service.ExchangeCodeAsync(consume.Code, CancellationToken.None);
        Assert.Equal(SsoOperationStatus.Invalid, codeReplay.Status);
    }

    [Theory]
    [InlineData("wrong-subject", "investor-chat")]
    [InlineData("TestUser", "wrong-audience")]
    public async Task TicketWithUnexpectedSubjectOrAudienceIsRejected(string subject, string audience)
    {
        var service = CreateService(new UserAccount { UserName = "DemoAccount" });
        var ticket = CreateTicket(Secret, subject, audience);

        var result = await service.ConsumeTicketAsync(ticket, CancellationToken.None);

        Assert.Equal(SsoOperationStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task ExpiredTicketIsRejected()
    {
        var service = CreateService(new UserAccount { UserName = "DemoAccount" });
        var ticket = CreateTicket(Secret, "TestUser", "investor-chat", issuedAt: DateTimeOffset.UtcNow.AddMinutes(-2));

        var result = await service.ConsumeTicketAsync(ticket, CancellationToken.None);

        Assert.Equal(SsoOperationStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task TicketSignedWithAnotherSecretIsRejected()
    {
        var service = CreateService(new UserAccount { UserName = "DemoAccount" });
        var ticket = CreateTicket("different-secret-with-at-least-thirty-two-bytes", "TestUser", "investor-chat");

        var result = await service.ConsumeTicketAsync(ticket, CancellationToken.None);

        Assert.Equal(SsoOperationStatus.Invalid, result.Status);
    }

    private static IPortfolioHubSsoService CreateService(UserAccount user)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PortfolioHubSso:SharedSecret"] = Secret,
                ["PortfolioHubSso:AllowedSubject"] = "TestUser",
                ["PortfolioHubSso:DemoUserName"] = "DemoAccount"
            })
            .Build();
        return new PortfolioHubSsoService(
            configuration,
            new SingleUserRepository(user),
            new TestJwtTokenGenerator(),
            new PortfolioHubSsoTicketStore());
    }

    private static string CreateTicket(
        string secret,
        string subject,
        string audience,
        DateTimeOffset? issuedAt = null)
    {
        var issued = issuedAt ?? DateTimeOffset.UtcNow;
        var header = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new { alg = "HS256", typ = "JWT" }));
        var payload = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(new
        {
            iss = "PortfolioHub",
            aud = audience,
            sub = subject,
            iat = issued.ToUnixTimeSeconds(),
            exp = issued.AddSeconds(60).ToUnixTimeSeconds(),
            jti = Base64UrlEncode(RandomNumberGenerator.GetBytes(32))
        }));
        var signingInput = $"{header}.{payload}";
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.ASCII.GetBytes(signingInput));
        return $"{signingInput}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed class SingleUserRepository(UserAccount user) : IUserRepository
    {
        public Task<UserAccount?> FindByUserNameAsync(string userName, CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName == userName ? user : null);

        public Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken) =>
            Task.FromResult(user.UserName == userName);

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(user.Email == email);

        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class TestJwtTokenGenerator : IJwtTokenGenerator
    {
        public GeneratedToken GenerateToken(UserAccount user) => new("test-jwt", DateTimeOffset.UtcNow.AddMinutes(15));
    }
}
