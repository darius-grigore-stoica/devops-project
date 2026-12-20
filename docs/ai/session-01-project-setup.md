# AI Session 01 — Project Setup, Dockerization & 3-Tier Verification

**Date:** 2026-12-16 – 2026-12-17  
**Status:** Finished  
**Goal:** Initialize `C:\Users\dariu\devops-project`, build a minimal 3-tier starter app (ReactJS + ASP.NET Core .NET 10 + Oracle DB), containerize it hands-on, and verify all 3 tiers locally.

---

## What Was Built
- **Workspace & Docs:** `README.md`, `.gitignore`, `docs/architecture.md`, `docs/learning-log.md`, `docs/ai/`
- **3-Tier Starter App (`apps/three-tier-starter/`):**
  - `api/` — ASP.NET Core Web API (.NET 10) with `/api/health`, `/api/health/db`, `/api/health/summary`
  - `web/` — ReactJS + Vite health dashboard + `nginx.conf` reverse proxy (`/api/` → `http://api:8080/api/`)
  - `db/init/01_init.sql` — Oracle initialization script
  - `api/Dockerfile`, `web/Dockerfile`, `docker-compose.yml` — Authored and debugged hands-on by the user

## Key Concepts & Fixes Learned
1. **Multi-stage Dockerfiles (.NET & React):**
   - Use `sdk` / `node` for the `build` stage and slim `aspnet` / `nginx` images for the `final` stage.
   - `RUN` executes at build time; `ENTRYPOINT` / `CMD` executes at container startup.
   - Copy `*.csproj` / `package*.json` first and restore/install before copying source code to maximize Docker layer caching.
   - In `.NET`, `COPY --from=build /app/publish .` is required (not just the `.dll`), and `USER app` runs the container as non-root on port `8080`.
2. **Docker Compose:**
   - Default filename is `docker-compose.yml` (hyphen, not underscore).
   - `ports:` uses `"HOST:CONTAINER"` strings in a YAML list; `environment:` uses either `KEY: value` mapping or `- KEY=value` list.
   - Service names (`db`, `api`) act as internal DNS hostnames.
3. **GitHub Push:**
   - GitHub requires `sha1` object format (`git init -b main --object-format=sha1`); `sha256` local repos are rejected on push.

## Next Session Plan
1. Expand `three-tier-starter` into a simple **CRUD** application.
2. Add **unit tests** for the backend/frontend.
3. Learn and build **GitHub Actions CI (`.github/workflows/ci.yml`)** to run builds and tests automatically.
