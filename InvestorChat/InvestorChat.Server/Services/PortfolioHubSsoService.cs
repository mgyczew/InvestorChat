using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using InvestorChat.Application.Auth;
using InvestorChat.Application.Persistence;
using InvestorChat.Application.Security;
using Microsoft.IdentityModel.Tokens;

namespace InvestorChat.Server.Services;

public enum SsoOperationStatus
{
    Success,
    Invalid,
    Unavailable
}

public sealed record SsoConsumeResult(SsoOperationStatus Status, string? Code = null);

public sealed record SsoExchangeResult(SsoOperationStatus Status, AuthResult? Authentication = null);

public interface IPortfolioHubSsoService
{
    Task<SsoConsumeResult> ConsumeTicketAsync(string? ticket, CancellationToken cancellationToken);
    Task<SsoExchangeResult> ExchangeCodeAsync(string? code, CancellationToken cancellationToken);
}

public interface IPortfolioHubSsoTicketStore
{
    bool TryCreateExchangeCode(string ticketId, DateTimeOffset ticketExpiresAtUtc, string userName, out string code);
    string? ConsumeExchangeCode(string code);
}

public sealed class PortfolioHubSsoTicketStore : IPortfolioHubSsoTicketStore
{
    private static readonly TimeSpan ExchangeCodeLifetime = TimeSpan.FromSeconds(60);
    private readonly object _sync = new();
    private readonly Dictionary<string, DateTimeOffset> _usedTicketIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PendingSsoExchange> _exchangeCodes = new(StringComparer.Ordinal);

    public bool TryCreateExchangeCode(string ticketId, DateTimeOffset ticketExpiresAtUtc, string userName, out string code)
    {
        var now = DateTimeOffset.UtcNow;
        lock (_sync)
        {
            RemoveExpiredEntries(now);
            if (_usedTicketIds.ContainsKey(ticketId))
            {
                code = string.Empty;
                return false;
            }

            code = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
            _usedTicketIds.Add(ticketId, ticketExpiresAtUtc.AddSeconds(5));
            _exchangeCodes.Add(code, new PendingSsoExchange(userName, now.Add(ExchangeCodeLifetime)));
            return true;
        }
    }

    public string? ConsumeExchangeCode(string code)
    {
        lock (_sync)
        {
            var now = DateTimeOffset.UtcNow;
            RemoveExpiredEntries(now);
            if (!_exchangeCodes.Remove(code, out var exchange) || exchange.ExpiresAtUtc <= now)
                return null;

            return exchange.UserName;
        }
    }

    private void RemoveExpiredEntries(DateTimeOffset now)
    {
        foreach (var ticketId in _usedTicketIds.Where(entry => entry.Value <= now).Select(entry => entry.Key).ToArray())
            _usedTicketIds.Remove(ticketId);

        foreach (var code in _exchangeCodes.Where(entry => entry.Value.ExpiresAtUtc <= now).Select(entry => entry.Key).ToArray())
            _exchangeCodes.Remove(code);
    }

    private static string Base64UrlEncode(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed record PendingSsoExchange(string UserName, DateTimeOffset ExpiresAtUtc);
}

public sealed class PortfolioHubSsoService(
    IConfiguration configuration,
    IUserRepository users,
    IJwtTokenGenerator tokenGenerator,
    IPortfolioHubSsoTicketStore ticketStore) : IPortfolioHubSsoService
{
    private const string Issuer = "PortfolioHub";
    private const string Audience = "investor-chat";
    private static readonly TimeSpan TicketLifetime = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(5);
    private readonly string? _sharedSecret = configuration["PortfolioHubSso:SharedSecret"];
    private readonly string? _allowedSubject = configuration["PortfolioHubSso:AllowedSubject"];
    private readonly string? _demoUserName = configuration["PortfolioHubSso:DemoUserName"];

    private bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_sharedSecret) && Encoding.UTF8.GetByteCount(_sharedSecret) >= 32 &&
        !string.IsNullOrWhiteSpace(_allowedSubject) && !string.IsNullOrWhiteSpace(_demoUserName);

    public async Task<SsoConsumeResult> ConsumeTicketAsync(string? ticket, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            return new SsoConsumeResult(SsoOperationStatus.Unavailable);

        if (!TryValidateTicket(ticket, out var ticketId, out var ticketExpiresAtUtc))
            return new SsoConsumeResult(SsoOperationStatus.Invalid);

        var user = await users.FindByUserNameAsync(_demoUserName!, cancellationToken);
        if (user is null)
            return new SsoConsumeResult(SsoOperationStatus.Invalid);

        return ticketStore.TryCreateExchangeCode(ticketId, ticketExpiresAtUtc, user.UserName, out var code)
            ? new SsoConsumeResult(SsoOperationStatus.Success, code)
            : new SsoConsumeResult(SsoOperationStatus.Invalid);
    }

    public async Task<SsoExchangeResult> ExchangeCodeAsync(string? code, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            return new SsoExchangeResult(SsoOperationStatus.Unavailable);

        if (string.IsNullOrWhiteSpace(code) || code.Length > 128)
            return new SsoExchangeResult(SsoOperationStatus.Invalid);

        var userName = ticketStore.ConsumeExchangeCode(code);
        if (userName is null)
            return new SsoExchangeResult(SsoOperationStatus.Invalid);

        var user = await users.FindByUserNameAsync(userName, cancellationToken);
        if (user is null)
            return new SsoExchangeResult(SsoOperationStatus.Invalid);

        var token = tokenGenerator.GenerateToken(user);
        return new SsoExchangeResult(
            SsoOperationStatus.Success,
            new AuthResult(true, string.Empty, token.Value, user.UserName, token.ExpiresAtUtc));
    }

    private bool TryValidateTicket(string? ticket, out string ticketId, out DateTimeOffset expiresAtUtc)
    {
        ticketId = string.Empty;
        expiresAtUtc = default;
        if (string.IsNullOrWhiteSpace(ticket) || ticket.Length > 8192)
            return false;

        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        if (!handler.CanReadToken(ticket))
            return false;

        try
        {
            var validationParameters = new TokenValidationParameters
            {
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_sharedSecret!)),
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                ValidAudience = Audience,
                ValidateLifetime = true,
                ClockSkew = ClockSkew,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
            };
            handler.ValidateToken(ticket, validationParameters, out var validatedToken);
            if (validatedToken is not JwtSecurityToken jwt ||
                !string.Equals(jwt.Header.Alg, SecurityAlgorithms.HmacSha256, StringComparison.Ordinal) ||
                !string.Equals(jwt.Issuer, Issuer, StringComparison.Ordinal) ||
                jwt.Audiences.Count() != 1 ||
                !string.Equals(jwt.Audiences.Single(), Audience, StringComparison.Ordinal) ||
                !string.Equals(jwt.Subject, _allowedSubject, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(jwt.Id) ||
                jwt.Id.Length is < 32 or > 128 ||
                jwt.Id.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_') ||
                !TryGetUnixTimestamp(jwt, JwtRegisteredClaimNames.Iat, out var issuedAtSeconds) ||
                !TryGetUnixTimestamp(jwt, JwtRegisteredClaimNames.Exp, out var expiresAtSeconds))
            {
                return false;
            }

            var issuedAtUtc = DateTimeOffset.FromUnixTimeSeconds(issuedAtSeconds);
            expiresAtUtc = DateTimeOffset.FromUnixTimeSeconds(expiresAtSeconds);
            var now = DateTimeOffset.UtcNow;
            if (expiresAtUtc - issuedAtUtc != TicketLifetime ||
                issuedAtUtc > now.Add(ClockSkew) ||
                expiresAtUtc <= now.Subtract(ClockSkew))
            {
                return false;
            }

            ticketId = jwt.Id;
            return true;
        }
        catch (Exception exception) when (exception is SecurityTokenException or ArgumentException or FormatException or JsonException)
        {
            return false;
        }
    }

    private static bool TryGetUnixTimestamp(JwtSecurityToken token, string claimName, out long timestamp)
    {
        timestamp = 0;
        if (!token.Payload.TryGetValue(claimName, out var value))
            return false;

        return value is long longValue
            ? (timestamp = longValue) > 0
            : value is int intValue && (timestamp = intValue) > 0;
    }
}
