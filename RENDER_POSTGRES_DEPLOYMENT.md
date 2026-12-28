# Render deployment with PostgreSQL

The application needs a separate PostgreSQL database. The Docker image contains the web application only; `localhost:5432` inside the web container is not the Render database.

## Fix the existing Render service

1. In the Render Dashboard, create a **PostgreSQL** database in the same region as the web service. Wait until its status is **Available**.
2. Open the database's **Connect** details and copy its **Internal Database URL**.
3. Open the web service's **Environment** settings and add:
   - `DATABASE_URL` = the copied Internal Database URL. Alternatively, name it `ConnectionStrings__DefaultConnection`.
   - `Jwt__Key` = a new random secret of at least 32 characters
   - `Jwt__Issuer` = `InvestorChat`
   - `Jwt__Audience` = `InvestorChatUsers`
   - `ASPNETCORE_ENVIRONMENT` = `Production`
4. Save the changes and redeploy. The app converts Render's PostgreSQL URL to the Npgsql format and applies EF migrations during startup.
5. Confirm the deploy succeeds in the service logs and check `https://<your-service>.onrender.com/api/health`.

Keep the database and web service in the same Render region so the internal URL works. Do not use `localhost` or the database's external URL from the Render web service.

## Blueprint for a new Render environment

The repository includes [`render.yaml`](./render.yaml). In Render, choose **New + > Blueprint**, connect this repository, and follow the prompts. The Blueprint creates the Docker web service and its PostgreSQL database, and wires the database URL and generated JWT key automatically.

The Blueprint currently uses Render's free plans to avoid creating paid resources without your approval. Render's free PostgreSQL databases expire after 30 days, so they are suitable only for testing. For persistent production data, select a paid PostgreSQL plan before deploying.

## Existing data

This configuration points the app to a newly created database; it does not migrate or copy data from any other database. Back up and migrate any existing data before switching the service's connection string.
