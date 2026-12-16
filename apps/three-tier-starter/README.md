# Three-Tier Starter App

Minimal 3-tier application demonstrating connectivity across:
- **Web (`web/`):** ReactJS + Vite (Nginx in container)
- **API (`api/`):** ASP.NET Core Web API (.NET 10)
- **Database (`db/`):** Oracle Database Free (`FREEPDB1`)

## Option 1: Run Everything via Docker Compose

> Requires Docker Desktop.

```powershell
cd C:\Users\dariu\devops-project\apps\three-tier-starter
docker compose up --build
```

Then open:
- **React UI:** http://localhost:3000
- **API Health:** http://localhost:5080/api/health
- **API + Oracle DB Health:** http://localhost:5080/api/health/summary

## Option 2: Run API & Web Locally (Without Full Compose)

You can run the .NET API and React dev server directly on Windows even before Oracle DB is running—the API will start cleanly and report the Oracle DB as `disconnected` until a database is reachable.

1. **Terminal 1 (.NET 10 API on port 5080):**
   ```powershell
   cd C:\Users\dariu\devops-project\apps\three-tier-starter\api
   dotnet run
   ```
2. **Terminal 2 (ReactJS on port 5173):**
   ```powershell
   cd C:\Users\dariu\devops-project\apps\three-tier-starter\web
   npm install
   npm run dev
   ```
3. Open http://localhost:5173 in your browser.
