# InvestorChat 📈💬

Aplikacja do śledzenia portfela inwestycyjnego z funkcją czatu i analizy rynkowej.

## 🎯 Funkcje

- 👤 Autentykacja użytkowników (JWT)
- 💼 Zarządzanie portfelem inwestycyjnym
- 📊 Śledzenie cen akcji w rzeczywistym czasie
- 💬 Czat SignalR w czasie rzeczywistym
- 📈 Dane rynkowe z Yahoo Finance i Bankier.pl
- 🌐 Blazor WebAssembly frontend
- 🔒 Bezpieczne API (.NET 10)

## 🚀 Quick Start

### Docker Compose (Recommended)

```bash
# 1. Clone repository
git clone https://github.com/mgyczew/InvestorChat.git
cd InvestorChat

# 2. Start with Docker Compose
docker-compose up --build

# 3. Open browser
# Frontend: http://localhost:8080
# API: http://localhost:8080/api/health
```

**Note**: `.env` file contains default development credentials. Create it from `.env.example` if needed.

### Local Development

#### Prerequisites
- .NET 10 SDK
- PostgreSQL 17+
- Node.js (optional, for frontend tooling)

#### Setup

```bash
# 1. Clone repository
git clone https://github.com/mgyczew/InvestorChat.git
cd InvestorChat

# 2. Create local database
createdb investorchat
# Or using psql:
# psql -U postgres
# CREATE DATABASE investorchat;

# 3. Set connection string
# Windows (PowerShell):
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=investorchat;Username=postgres"

# Linux/Mac (bash):
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=investorchat;Username=postgres"

# 4. Set JWT Key
$env:Jwt__Key = "your-secret-key-at-least-32-characters-long"

# 5. Run migrations and start
cd InvestorChat/InvestorChat.Server
dotnet run
```

App will be available at `https://localhost:7098`

## 📋 Configuration

### Required Environment Variables

| Variable | Description | Example |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection | `Host=localhost;Port=5432;Database=investorchat;Username=postgres` |
| `Jwt__Key` | JWT signing key (min 32 chars) | `Your-Secret-Key-Must-Be-At-Least-32-Characters` |
| `Jwt__Issuer` | JWT issuer | `InvestorChat` |
| `Jwt__Audience` | JWT audience | `InvestorChatUsers` |
| `ASPNETCORE_ENVIRONMENT` | Environment | `Development` or `Production` |

### Optional Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `ASPNETCORE_HTTP_PORTS` | `5000` | HTTP port |
| `Cors:AllowedOrigins` | Auto-detected | CORS origins |

## 📦 Project Structure

```
InvestorChat/
├── InvestorChat.Client/          # Blazor WebAssembly frontend
├── InvestorChat.Server/          # ASP.NET Core backend
├── InvestorChat.Application/     # Business logic (use cases)
├── InvestorChat.Infrastructure/  # Data access, external services
├── InvestorChat.Domain/          # Domain models and interfaces
├── Dockerfile                    # Docker build configuration
├── docker-compose.yml            # Docker Compose services
└── README.md                     # This file
```

## 🐳 Docker Deployment

### Local Docker

```bash
# Build and run with Docker Compose
docker-compose up --build

# View logs
docker-compose logs -f app

# Stop services
docker-compose down

# Clean everything (including volumes)
docker-compose down -v
```

### Production Deployment (Render.com)

See [RENDER_SETUP.md](./RENDER_SETUP.md) for detailed instructions on deploying to Render.

**Quick summary:**
1. Create PostgreSQL database on Render
2. Create Web Service linked to GitHub
3. Set environment variables in Render dashboard
4. Push to `main` branch - automatic deployment!

## 🧪 Development

### Build

```bash
dotnet build
```

### Run Tests

```bash
dotnet test
```

### Format Code

```bash
dotnet format
```

## 📚 API Endpoints

### Health Check
- `GET /api/health` - Application health status

### Market Data
- `GET /api/market/quotes` - Get market quotes
- `GET /api/market/quotes/{symbol}` - Get specific quote

### Authentication
- `POST /api/auth/register` - Register user
- `POST /api/auth/login` - Login user

### Watchlist
- `GET /api/watchlist` - Get user watchlist
- `POST /api/watchlist` - Add to watchlist
- `DELETE /api/watchlist/{id}` - Remove from watchlist

### Portfolio
- `GET /api/portfolio` - Get user portfolio
- `POST /api/portfolio/import` - Import CSV
- `PUT /api/portfolio/{id}` - Update position

### SignalR Hubs
- `/chathub` - Chat (requires authentication)
- `/markethub` - Market data stream

## 🔐 Security

- JWT authentication with configurable key
- Secure password hashing (ASP.NET Identity)
- CORS configuration for frontend
- SQL injection prevention (EF Core)
- Rate limiting on auth endpoints

**Production Security Checklist:**
- [ ] Change `Jwt__Key` to strong random value
- [ ] Use HTTPS only
- [ ] Enable HTTPS redirect
- [ ] Set `ASPNETCORE_ENVIRONMENT=Production`
- [ ] Use strong database password
- [ ] Configure CORS origins for your domain
- [ ] Enable database backups

## 🐛 Troubleshooting

### "ConnectionStrings:DefaultConnection is required"
- Ensure `ConnectionStrings__DefaultConnection` environment variable is set
- Check PostgreSQL is running and accessible
- Verify credentials in connection string

### "Jwt:Key must contain at least 32 bytes"
- Set `Jwt__Key` to a string with minimum 32 characters

### Database migrations fail
- Ensure database exists and is accessible
- Check PostgreSQL version (17+ recommended)
- Run: `docker-compose exec app dotnet ef database update`

### Frontend not loading
- Check browser console for errors (F12)
- Ensure `/api/health` endpoint responds
- Check CORS configuration

## 📝 Development Workflow

1. Create feature branch: `git checkout -b feature/my-feature`
2. Make changes and test locally
3. Commit: `git commit -m "feat: add my feature"`
4. Push: `git push origin feature/my-feature`
5. Create Pull Request on GitHub
6. After merge, automatically deploys to Render

## 🎓 Technologies

### Frontend
- **Blazor WebAssembly** - Interactive web UI
- **Bootstrap 5** - Responsive design
- **SignalR Client** - Real-time communication

### Backend
- **.NET 10** - Modern C# framework
- **ASP.NET Core** - Web API framework
- **Entity Framework Core** - ORM for data access
- **PostgreSQL** - Relational database
- **SignalR** - Real-time communication
- **JWT** - Token-based authentication

## 📄 License

MIT

## 👤 Author

Michał Gyczewski

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.

---

**Happy Investing! 🚀📈**
