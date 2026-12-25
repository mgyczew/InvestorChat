# Deployment do Render.com (Reducer)

## Konfiguracja bazy danych

### 1. Utwórz PostgreSQL Database na Render.com

1. Zaloguj się do [Render Dashboard](https://dashboard.render.com)
2. Kliknij **New +** → **PostgreSQL**
3. Wypełnij formularz:
   - **Name**: `investorchat-db`
   - **Database**: `investorchat`
   - **User**: `investorchat`
   - Render wygeneruje password - skopiuj go!
   - **Region**: Wybierz ten sam co dla Web Service
   - **Pricing Tier**: Free tier jest ok dla development

4. Po utworzeniu, skopiuj **Internal Database URL** (będzie potrzebny)

---

## Konfiguracja Web Service

### 2. Utwórz Web Service na Render.com

1. Kliknij **New +** → **Web Service**
2. Połącz GitHub repo:
   - **Repository**: `mgyczew/InvestorChat`
   - **Branch**: `main`

3. Wypełnij formularz:
   - **Name**: `investorchat-app`
   - **Region**: Ten sam co baza danych!
   - **Runtime**: Docker
   - **Build Command**: (pozostaw puste - Dockerfile ma to)
   - **Start Command**: (pozostaw puste - Dockerfile ma to)

---

### 3. Ustawienia zmiennych środowiskowych

Przejdź do **Environment** w ustawieniach Web Service i dodaj:

| Variable | Wartość |
|----------|---------|
| `ConnectionStrings__DefaultConnection` | `Host=<DB_HOSTNAME>;Port=5432;Database=investorchat;Username=investorchat;Password=<DB_PASSWORD>` |
| `Jwt__Issuer` | `InvestorChat` |
| `Jwt__Audience` | `InvestorChatUsers` |
| `Jwt__Key` | Wygeneruj losowy ciąg min. 32 znaki (np. `your-secret-key-must-be-at-least-32-characters-long`) |
| `ASPNETCORE_HTTP_PORTS` | `8080` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

**Gdzie znaleźć `<DB_HOSTNAME>` i `<DB_PASSWORD>`?**
- Po utworzeniu PostgreSQL na Render, przejdź do bazy danych
- W **Connections** będzie **Internal Database URL** w formacie:
  ```
  postgresql://investorchat:<PASSWORD>@<HOSTNAME>:5432/investorchat
  ```
- Użyj `<PASSWORD>` i `<HOSTNAME>` z tego URL

---

### 4. Powiąż Web Service z bazą danych

1. W ustawieniach Web Service, przejdź do **Databases**
2. Dodaj PostgreSQL database (`investorchat-db`)
3. Render automatycznie ustawi zmienne środowiskowe

---

## Deployment

Po zatwierdzeniu ustawień:
1. Render automatycznie builduje Dockerfile
2. Uruchamia kontenery
3. Aplikacja powinna być dostępna pod przypisanym URL (np. `https://investorchat-app.onrender.com`)

---

## Troubleshooting

### Błąd: `ConnectionStrings:DefaultConnection is required`
- Sprawdź czy `ConnectionStrings__DefaultConnection` jest ustawiony w Environment
- Zweryfikuj czy Password i Hostname z bazy danych są prawidłowe
- Czekaj 1-2 minuty aż DNS się propaguje

### Błąd: `Jwt:Key must contain at least 32 bytes`
- `Jwt__Key` musi mieć minimum 32 znaki (preferowane 64+)
- Generuj silne hasła, np: `ChangeMe-ThisIsVeryLongAndStrongPasswordFor32Plus!`

### Baza danych nie reaguje
- Upewnij się że Web Service i Database są w tym samym regionie
- Sprawdź czy Internal Database URL jest używany (nie External)
- Czekaj na inicjalizację bazy - może trwać kilka minut

---

## Local Development (Docker Compose)

```bash
docker-compose up --build
```

Aplikacja będzie dostępna na `http://localhost:8080`

---

## Production Security Notes

⚠️ **WAŻNE DLA PRODUCTION:**
- Zmień `Jwt__Key` na silne, losowe hasło (min 64 znaki)
- Nie commituj secrets do repo
- Użyj Render.com Secret Files dla production keys
- Regularnie rotuj JWT Key i Database Password
