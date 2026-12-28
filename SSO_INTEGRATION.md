# Portfolio Hub SSO

InvestorChat supports the Portfolio Hub one-time HS256 ticket flow. Configure the same random secret on both services; use at least 32 UTF-8 bytes and do not commit it.

## Configuration

On InvestorChat, set these environment variables:

- `PortfolioHubSso__SharedSecret` — the shared signing secret.
- `PortfolioHubSso__AllowedSubject` — the exact permitted `sub` value, normally `TestUser`.
- `PortfolioHubSso__DemoUserName` — an existing InvestorChat account to sign in as, normally `TestUser`.

On Portfolio Hub, configure:

- `Wake__Sso__investor-chat__SharedSecret` — the same secret.
- `Wake__Sso__investor-chat__Username` — the same subject as `PortfolioHubSso__AllowedSubject`.

The Hub project entry must use `https://investorchat.onrender.com/sso/consume`. The default database seeder creates `TestUser` only when the users table is empty; if the database already contains users, provision the configured demo account before enabling SSO. Never use SSO to create accounts or grant roles from ticket claims.

## Flow

1. Portfolio Hub submits a form-encoded `ticket` to `POST /sso/consume`.
2. InvestorChat verifies the HS256 signature, `iss=PortfolioHub`, the single `aud=investor-chat`, the configured subject, the 60-second `iat`/`exp` window, and an unused `jti`.
3. InvestorChat redirects to `/sso/callback` with a random one-time code that expires after 60 seconds.
4. The callback removes the code from the browser URL, posts it as JSON to `POST /sso/exchange`, and stores the resulting ordinary InvestorChat JWT in session storage, as with password login.

Tickets and exchange codes are single-use within one running server process. Keep InvestorChat to one instance; use a shared persistent/distributed store before scaling to multiple instances. Serve the production endpoint only through HTTPS.
