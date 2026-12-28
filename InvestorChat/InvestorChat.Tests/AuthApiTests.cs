using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using InvestorChat.Application.Auth;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace InvestorChat.Tests;

public sealed class AuthApiTests : IAsyncLifetime
{
    private SqliteApiFactory factory = null!;

    public async Task InitializeAsync()
    {
        factory = new SqliteApiFactory();
        await factory.InitializeAsync();
    }

    public Task DisposeAsync() => factory.DisposeAsync();

    [Fact]
    public async Task RegisteredUserCanAuthenticateAndPersistWatchlist()
    {
        using var client = factory.CreateClient();
        var userName = $"user{Guid.NewGuid():N}";
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            UserName = userName,
            Email = $"{userName}@example.test",
            Password = "strong-password-123"
        });

        Assert.True(registerResponse.StatusCode == HttpStatusCode.OK, await registerResponse.Content.ReadAsStringAsync());
        var result = await registerResponse.Content.ReadFromJsonAsync<AuthResult>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Token);
        Assert.True(result.ExpiresAtUtc > DateTimeOffset.UtcNow);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
        var saveResponse = await client.PutAsJsonAsync("/api/watchlist", new { symbols = new[] { "PKN", "CDR" } });
        Assert.Equal(HttpStatusCode.NoContent, saveResponse.StatusCode);

        client.DefaultRequestHeaders.Authorization = null;
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            UserName = userName,
            Password = "strong-password-123"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginResult = await loginResponse.Content.ReadFromJsonAsync<AuthResult>();
        Assert.NotNull(loginResult?.Token);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginResult.Token);
        var savedSymbols = await client.GetFromJsonAsync<string[]>("/api/watchlist");
        Assert.Equal(new[] { "PKN", "CDR" }, savedSymbols);
    }

    [Fact]
    public async Task LoginWithWrongPasswordReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        var userName = $"user{Guid.NewGuid():N}";
        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            UserName = userName,
            Email = $"{userName}@example.test",
            Password = "strong-password-123"
        });

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            UserName = userName,
            Password = "incorrect-password"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsMissingFieldsWithoutServerError()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new { userName = (string?)null, password = "abc123456" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedWatchlistRequiresJwt()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/watchlist");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NewUserHasAnEmptyWatchlist()
    {
        using var client = factory.CreateClient();
        var userName = $"user{Guid.NewGuid():N}";
        using var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            UserName = userName,
            Email = $"{userName}@example.test",
            Password = "strong-password-123"
        });
        var result = await registerResponse.Content.ReadFromJsonAsync<AuthResult>();
        Assert.NotNull(result?.Token);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
        var symbols = await client.GetFromJsonAsync<string[]>("/api/watchlist");

        Assert.NotNull(symbols);
        Assert.Empty(symbols);
    }

    [Fact]
    public async Task PortfolioHubSsoTicketCreatesAnApplicationTokenAndCanOnlyBeUsedOnce()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var ticket = CreatePortfolioHubTicket("TestUser");

        using var consumeResponse = await client.PostAsync("/sso/consume", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("ticket", ticket)
        ]));

        Assert.Equal(HttpStatusCode.Redirect, consumeResponse.StatusCode);
        Assert.StartsWith("/sso/callback?code=", consumeResponse.Headers.Location?.OriginalString);
        var location = new Uri(client.BaseAddress!, consumeResponse.Headers.Location!);
        var code = Uri.UnescapeDataString(location.Query["?code=".Length..]);

        using var exchangeResponse = await client.PostAsJsonAsync("/sso/exchange", new { code });
        Assert.Equal(HttpStatusCode.OK, exchangeResponse.StatusCode);
        var result = await exchangeResponse.Content.ReadFromJsonAsync<AuthResult>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("TestUser", result.UserName);
        Assert.NotNull(result.Token);
        Assert.True(result.ExpiresAtUtc > DateTimeOffset.UtcNow);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
        var currentUser = await client.GetFromJsonAsync<System.Text.Json.JsonElement>("/api/auth/me");
        Assert.Equal("TestUser", currentUser.GetProperty("userName").GetString());

        using var codeReplayResponse = await client.PostAsJsonAsync("/sso/exchange", new { code });
        Assert.Equal(HttpStatusCode.Unauthorized, codeReplayResponse.StatusCode);

        using var ticketReplayResponse = await client.PostAsync("/sso/consume", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("ticket", ticket)
        ]));
        Assert.Equal(HttpStatusCode.Unauthorized, ticketReplayResponse.StatusCode);
    }

    [Fact]
    public async Task PortfolioHubSsoRejectsTicketForAnotherSubject()
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var ticket = CreatePortfolioHubTicket("unapproved-user");

        using var response = await client.PostAsync("/sso/consume", new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("ticket", ticket)
        ]));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string CreatePortfolioHubTicket(string subject)
    {
        var now = DateTimeOffset.UtcNow;
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SqliteApiFactory.PortfolioHubSsoSecret));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject),
            new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(JwtRegisteredClaimNames.Jti, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_'))
        };
        var ticket = new JwtSecurityToken(
            issuer: "PortfolioHub",
            audience: "investor-chat",
            claims: claims,
            notBefore: null,
            expires: now.AddSeconds(60).UtcDateTime,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(ticket);
    }
}
