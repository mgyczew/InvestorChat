# Render deployment

The app uses SQLite by default. No separate PostgreSQL database or database URL is required.

## Configure the existing service

1. In Render, open the web service's **Environment** settings.
2. Set `Database__Path` to `/tmp/investorchat.db` for a no-cost setup, or `/var/data/investorchat.db` if a persistent disk is mounted at `/var/data`.
3. Set `Jwt__Key` to a private random secret of at least 32 characters. Keep `Jwt__Issuer=InvestorChat` and `Jwt__Audience=InvestorChatUsers`.
4. For PortfolioHub SSO, set `PortfolioHubSso__SharedSecret` to the same secret used by PortfolioHub. The SSO flow remains enabled and looks up its configured user in SQLite; make sure that user exists in the new database.
5. Save and redeploy. EF Core creates/updates the SQLite schema at startup. Check `/api/health` and the deploy logs.

The included Blueprint uses a free web service and `/tmp`, so the database is ephemeral: user accounts, portfolios, and SSO-backed data can be lost when Render restarts, sleeps, or redeploys the service. For durable data, upgrade to a plan that supports a persistent disk, mount it at `/var/data`, and set `Database__Path=/var/data/investorchat.db`. The Blueprint does not create paid resources.

A manually created Render service does not automatically adopt Blueprint settings. Set the environment values in its Dashboard. The Blueprint's `PortfolioHubSso__SharedSecret` is prompted as a secret; configure the same value in PortfolioHub.

Changing from PostgreSQL does not copy existing accounts or portfolios into the new SQLite file. Back up or migrate any PostgreSQL data you need before switching.

## Local Docker Compose

The root `docker-compose.yml` stores `investorchat.db` in the named `app_data` volume mounted at `/data`. Run `docker-compose up --build`; the volume survives container replacement. `docker-compose down -v` deletes the database volume.
