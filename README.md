# InvestorChat ????

Aplikacja do œledzenia portfela inwestycyjnego z funkcj¹ czatu i analizy rynkowej.

## ?? Funkcje

- ?? Autentykacja u¿ytkowników (JWT)
- ?? Zarz¹dzanie portfelem inwestycyjnym
- ?? Œledzenie cen akcji w rzeczywistym czasie
- ?? Czat SignalR w czasie rzeczywistym
- ?? Dane rynkowe z Yahoo Finance i Bankier.pl
- ?? Blazor WebAssembly frontend
- ?? Bezpieczne API (.NET 10)
- ??? SQLite baza danych (zero konfiguracji!)

## ?? Quick Start

### Docker Compose (Recommended)

\\\ash
# 1. Clone repository
git clone https://github.com/mgyczew/InvestorChat.git
cd InvestorChat

# 2. Start with Docker Compose
docker-compose up --build

# 3. Open browser
# Frontend: http://localhost:8080
# API: http://localhost:8080/api/health
\\\

**Note**: Baza danych (SQLite) tworzy siê automatycznie w \data/investorchat.db\

### Local Development

#### Prerequisites
- .NET 10 SDK
- Node.js (optional, for frontend tooling)

#### Setup

\\\ash
# 1. Clone repository
git clone https://github.com/mgyczew/InvestorChat.git
cd InvestorChat

# 2. Set JWT Key (minimum 32 characters)
# Windows (PowerShell):
\ = "your-secret-key-at-least-32-characters-long-change-this"

# Linux/Mac (bash):
export Jwt__Key="your-secret-key-at-least-32-characters-long-change-this"

# 3. Run migrations and start
cd InvestorChat/InvestorChat.Server
dotnet run
\\\

App will be available at `https://localhost:7098`.

SQLite database is created automatically at `data/investorchat.db` relative to the server's working directory.

## ?? Configuration

### Required Environment Variables

| Variable | Description | Example | Default |
|----------|-------------|---------|---------|
| \Jwt__Key\ | JWT signing key (min 32 chars) | \Your-Secret-Key-...\ | Required |
| \Jwt__Issuer\ | JWT issuer | \InvestorChat\ | Configured |
| \Jwt__Audience\ | JWT audience | \InvestorChatUsers\ | Configured |
| \ASPNETCORE_ENVIRONMENT\ | Environment | \Production\ | \Development\ |

### Database

- **SQLite** - created and migrated automatically at startup
- Database file: `data/investorchat.db` by default; override with `Database__Path`
- Docker Compose stores the database in a persistent named volume
- Render's free container storage is ephemeral; use a paid disk for durable user and SSO data

## ?? Project Structure

\\\
InvestorChat/
+¦¦ InvestorChat.Client/          # Blazor WebAssembly frontend
+¦¦ InvestorChat.Server/          # ASP.NET Core backend
+¦¦ InvestorChat.Application/     # Business logic (use cases)
+¦¦ InvestorChat.Infrastructure/  # Data access, external services
+¦¦ InvestorChat.Domain/          # Domain models and interfaces
+¦¦ Dockerfile                    # Docker build configuration
+¦¦ docker-compose.yml            # Docker Compose services
+¦¦ RENDER_SETUP.md              # Render.com deployment guide
L¦¦ README.md                     # This file
\\\

## ?? Docker Deployment

### Local Docker

\\\ash
# Build and run with Docker Compose
docker-compose up --build

# View logs
docker-compose logs -f app

# Stop services
docker-compose down

# Clean everything (including database)
docker-compose down -v
\\\

### Production Deployment (Render.com)

See [RENDER_SETUP.md](./RENDER_SETUP.md). SQLite runs inside the app container, so no separate database service or connection string is required.

On Render's free plan, the database file is on ephemeral storage and can be lost when the service restarts or redeploys. Use a paid persistent disk if you need durable user and SSO data.

## ?? Development

### Build

\\\ash
dotnet build
\\\

### Run Tests

\\\ash
dotnet test
\\\

### Format Code

\\\ash
dotnet format
\\\

## ?? API Endpoints

### Health Check
- \GET /api/health\ - Application health status

### Market Data
- \GET /api/market/quotes\ - Get market quotes
- \GET /api/market/quotes/{symbol}\ - Get specific quote

### Authentication
- \POST /api/auth/register\ - Register user
- \POST /api/auth/login\ - Login user

### Watchlist
- \GET /api/watchlist\ - Get user watchlist
- \POST /api/watchlist\ - Add to watchlist
- \DELETE /api/watchlist/{id}\ - Remove from watchlist

### Portfolio
- \GET /api/portfolio\ - Get user portfolio
- \POST /api/portfolio/import\ - Import CSV
- \PUT /api/portfolio/{id}\ - Update position

### SignalR Hubs
- \/chathub\ - Chat (requires authentication)
- \/markethub\ - Market data stream

## ?? Security

- JWT authentication with configurable key
- Secure password hashing (ASP.NET Identity)
- CORS configuration for frontend
- SQL injection prevention (EF Core)
- Rate limiting on auth endpoints

**Production Security Checklist:**
- [ ] Change \Jwt__Key\ to strong random value (64+ chars)
- [ ] Use HTTPS only
- [ ] Enable HTTPS redirect
- [ ] Set \ASPNETCORE_ENVIRONMENT=Production\
- [ ] Configure CORS origins for your domain
- [ ] Rotate JWT Key monthly
- [ ] Enable backups for SQLite database on Render

## ?? Troubleshooting

### "Jwt:Key must contain at least 32 bytes"
- Set \Jwt__Key\ to a string with minimum 32 characters
- Use strong, random values (64+ recommended)

### SQLite database errors
- Ensure write permissions in app directory
- For Docker: check volume mount (\data/\ directory)
- Delete \investorchat.db\ and restart to reset database

### Database migrations fail
- Run: \dotnet ef database update\ manually
- Check logs for detailed error messages

### Frontend not loading
- Check browser console for errors (F12)
- Ensure \/api/health\ endpoint responds
- Check CORS configuration

## ?? Development Workflow

1. Create feature branch: \git checkout -b feature/my-feature\
2. Make changes and test locally
3. Commit: \git commit -m "feat: add my feature"\
4. Push: \git push origin feature/my-feature\
5. Create Pull Request on GitHub
6. After merge, automatically deploys to Render

## ?? Technologies

### Frontend
- **Blazor WebAssembly** - Interactive web UI
- **Bootstrap 5** - Responsive design
- **SignalR Client** - Real-time communication

### Backend
- **.NET 10** - Modern C# framework
- **ASP.NET Core** - Web API framework
- **Entity Framework Core** - ORM for data access
- **SQLite** - Lightweight database
- **SignalR** - Real-time communication
- **JWT** - Token-based authentication

## ?? License

MIT

## ?? Author

Micha³ Gyczewski

## ?? Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

---

**Happy Investing! ????**