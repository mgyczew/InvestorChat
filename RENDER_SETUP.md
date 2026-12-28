# Render Deployment

**This legacy guide is outdated. Follow [RENDER_POSTGRES_DEPLOYMENT.md](./RENDER_POSTGRES_DEPLOYMENT.md); the app uses PostgreSQL, not an embedded SQLite database.**

## ? Wiadomoœæ: Baza SQLite wbudowana!

Nie musisz tworzyæ osobnej bazy danych! Aplikacja u¿ywa **SQLite** z automatyczn¹ persystencj¹.

---

## ?? Setup na Render.com - Superprosty!

### 1. Utwórz Web Service na Render.com

1. Zaloguj siê do [Render Dashboard](https://dashboard.render.com)
2. Kliknij **New +** › **Web Service**
3. Po³¹cz GitHub repo:
   - **Repository**: \mgyczew/InvestorChat\
   - **Branch**: \main\

4. Wype³nij formularz:
   - **Name**: \investorchat-app\
   - **Region**: Dowolny (zalecam EU)
   - **Runtime**: Docker
   - **Build Command**: (pozostaw puste)
   - **Start Command**: (pozostaw puste)

---

### 2. Ustaw zmienne œrodowiskowe

PrzejdŸ do **Environment** w ustawieniach Web Service i dodaj:

| Variable | Wartoœæ | Wymagane? |
|----------|---------|-----------|
| \Jwt__Key\ | Silne has³o min 32 znaki | ? TAK |
| \Jwt__Issuer\ | \InvestorChat\ | ? TAK |
| \Jwt__Audience\ | \InvestorChatUsers\ | ? TAK |
| \ASPNETCORE_ENVIRONMENT\ | \Production\ | ? Opcjonalnie |

**Gotowe! To wszystko!** ??

---

## ?? Generowanie \Jwt__Key\

Wygeneruj silne has³o (min 64 znaki). Opcje:

**Opcja 1 - Online (easiest):**
\\\
Otwórz: https://generate-random.org/
Liczba znaków: 64
Typ: Uppercase + Lowercase + Numbers
Skopiuj wynik
\\\

**Opcja 2 - Terminal PowerShell (Windows):**
\\\powershell
-join ((65..90) + (97..122) + (48..57) | Get-Random -Count 64 | % {[char]\})
\\\

**Opcja 3 - Linux/Mac:**
\\\ash
openssl rand -base64 48
\\\

Wklej wygenerowany ci¹g w polu \Jwt__Key\ na Render.

---

## ??? Baza danych - SQLite

- ? **Wbudowana** w aplikacji
- ? **Automatyczne backupy** - Render backupuje volumes
- ? **Persystentna** - dane prze¿ywaj¹ restarty
- ? **¯adnej konfiguracji** - nie musisz nic robiæ!

**Gdzie s¹ dane?**
- Plik: \/app/data/investorchat.db\ wewn¹trz kontenera
- Render automatycznie backupuje volume \data\

---

## ?? Deployment

Po zatwierdzeniu ustawieñ:

1. Render automatycznie builduje Dockerfile
2. Uruchamia kontenery
3. SQLite baza siê tworzy automatycznie
4. Migracje wykonuj¹ siê przy starcie
5. Aplikacja dostêpna pod URL z Render (np. \https://investorchat-app.onrender.com\)

---

## ?? Monitorowanie

W Render Dashboard:
- **Logs** - Logi aplikacji (sprawdzaj tam b³êdy)
- **Metrics** - CPU, Memory, Network
- **Events** - Historia deploymentów

---

## ?? Troubleshooting

### B³¹d: \Jwt:Key must contain at least 32 bytes\
- \Jwt__Key\ musi mieæ minimum 32 znaki
- Wklej d³u¿szy klucz (64+ znaków lepiej)

### B³¹d: \Jwt configuration is required\
- Upewnij siê ¿e ustawi³eœ:
  - \Jwt__Key\
  - \Jwt__Issuer\
  - \Jwt__Audience\
- Czekaj 1-2 minuty a¿ Render siê restartuje

### Aplikacja restartuje siê w kó³ko
- SprawdŸ **Logs** w Render Dashboard
- Szukaj b³êdów w stdout/stderr
- Upewnij siê ¿e JWT variables s¹ ustawione

### Gdzie znaleŸæ dane bazy?
- Render backupuje volume \/app/data\
- Mo¿esz pobraæ snapshot w panelu (nigdy nie wiesz kiedy siê przyda!)

---

## ?? Deployment Updates

Po commitach do \main\:
1. Render automatycznie detektuje zmiany
2. Builduje nowy image
3. Restartuje aplikacjê
4. SQLite dane persystuj¹

---

## ?? Local Development (Docker Compose)

\\\ash
# Start
docker-compose up --build

# Frontend: http://localhost:8080
# API health: http://localhost:8080/api/health

# Logs
docker-compose logs -f app

# Stop
docker-compose down

# Clean everything
docker-compose down -v
\\\

Baza automatycznie w \data/investorchat.db\

---

## ?? Security Reminders

- ? \Jwt__Key\ to secret - nigdy nie commituj go!
- ? Zmieniaj key raz na miesi¹c w production
- ? U¿ywaj HTTPS (Render.com daje certyfikat SSL free)
- ? Enable backups dla SQLite volume w Render

---

## ?? Ró¿nica: SQLite vs PostgreSQL

| Cecha | SQLite | PostgreSQL |
|-------|--------|-----------|
| Setup | 0 konfiguracji | Wymaga osobnej bazy |
| Koszt | Free (w container) | Free tier na Render |
| Persystencja | ? Volume | ? Managed service |
| Backupy | ? Render backupuje | ? Automatic |
| Scaling | ? Nie skaluje | ? Skaluje |
| Performance | Wystarczaj¹ca | Lepsza pod load |

**Dla Render.com Free Tier: SQLite jest idealnym wyborem!** ?

---

Gotowe do deployment! Push \main\ branch i obserwuj logs na Render Dashboard. ??