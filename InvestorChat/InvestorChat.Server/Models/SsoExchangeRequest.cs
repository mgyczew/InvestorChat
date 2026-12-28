namespace InvestorChat.Server.Models;

/// <summary>Contains the short-lived code returned by the Portfolio Hub SSO callback.</summary>
public sealed record SsoExchangeRequest(string? Code);
