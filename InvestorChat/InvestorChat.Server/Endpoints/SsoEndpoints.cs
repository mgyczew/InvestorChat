using InvestorChat.Server.Models;
using InvestorChat.Server.Services;
using Microsoft.AspNetCore.RateLimiting;

namespace InvestorChat.Server.Endpoints;

public static class SsoEndpoints
{
    public static RouteGroupBuilder MapSsoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/sso")
            .AllowAnonymous()
            .RequireRateLimiting("auth");

        group.MapPost("/consume", async Task<IResult> (
            HttpRequest request,
            IPortfolioHubSsoService sso,
            CancellationToken cancellationToken) =>
        {
            if (!string.Equals(
                    request.ContentType?.Split(';', 2)[0].Trim(),
                    "application/x-www-form-urlencoded",
                    StringComparison.OrdinalIgnoreCase) ||
                request.ContentLength is > 8192)
            {
                return Results.Problem(
                    "Oczekiwano formularza SSO z polem ticket.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            IFormCollection form;
            try
            {
                form = await request.ReadFormAsync(cancellationToken);
            }
            catch (InvalidDataException)
            {
                return Results.Problem(
                    "Formularz SSO jest nieprawidłowy.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            if (form.Count != 1 || !form.TryGetValue("ticket", out var ticketValues) || ticketValues.Count != 1)
            {
                return Results.Problem(
                    "Oczekiwano formularza SSO z pojedynczym polem ticket.",
                    statusCode: StatusCodes.Status400BadRequest);
            }

            var result = await sso.ConsumeTicketAsync(ticketValues[0], cancellationToken);
            return result.Status switch
            {
                SsoOperationStatus.Success => Results.Redirect($"/sso/callback?code={Uri.EscapeDataString(result.Code!)}"),
                SsoOperationStatus.Unavailable => Results.Problem(
                    "Logowanie Portfolio Hub SSO nie jest skonfigurowane.",
                    statusCode: StatusCodes.Status503ServiceUnavailable),
                _ => Results.Problem(
                    "Bilet SSO jest nieprawidłowy, wygasł lub został już użyty.",
                    statusCode: StatusCodes.Status401Unauthorized)
            };
        })
        .WithSummary("Consume a Portfolio Hub SSO ticket")
        .WithDescription("Accepts a one-time HS256 JWT in an application/x-www-form-urlencoded ticket field and redirects with a short-lived exchange code.")
        .Produces(StatusCodes.Status302Found)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("/exchange", async Task<IResult> (
            SsoExchangeRequest? request,
            IPortfolioHubSsoService sso,
            CancellationToken cancellationToken) =>
        {
            var result = await sso.ExchangeCodeAsync(request?.Code, cancellationToken);
            return result.Status switch
            {
                SsoOperationStatus.Success => Results.Ok(result.Authentication),
                SsoOperationStatus.Unavailable => Results.Problem(
                    "Logowanie Portfolio Hub SSO nie jest skonfigurowane.",
                    statusCode: StatusCodes.Status503ServiceUnavailable),
                _ => Results.Problem(
                    "Kod wymiany jest nieprawidłowy, wygasł lub został już użyty.",
                    statusCode: StatusCodes.Status401Unauthorized)
            };
        })
        .WithSummary("Exchange a one-time Portfolio Hub SSO code")
        .WithDescription("Exchanges a short-lived code for the same application JWT returned by password login.")
        .Produces<InvestorChat.Application.Auth.AuthResult>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return group;
    }
}
