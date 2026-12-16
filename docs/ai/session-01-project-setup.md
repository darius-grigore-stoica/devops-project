# AI Session 01 — Project Setup & 3-Tier Starter

**Date:** 2026-12-16  
**Goal:** Initialize `C:\Users\dariu\devops-project` as a multi-app DevOps workspace with a minimal 3-tier starter application (ReactJS + ASP.NET Core .NET 10 + Oracle DB) targeting AWS.

---

## Steps Performed

1. **Environment Check**
   - Verified local tooling: `.NET SDK 10.0.203`, `Node.js v22.14.0`, `Git 2.56.0`.
   - Noted `docker` is not currently on `PATH`.

2. **Workspace & Documentation Scaffolding**
   - Created `C:\Users\dariu\devops-project` with:
     - `README.md` — repository overview
     - `.gitignore` — rules for .NET, Node, Terraform, and secrets
     - `docs/architecture.md` — 3-tier architecture & AWS mapping
     - `docs/learning-log.md` — personal DevOps learning journal
     - `docs/ai/` — directory for AI session logs and agent/skill proposals

3. **3-Tier Starter App (`apps/three-tier-starter/`)**
   - **Backend (`api/`):** ASP.NET Core Web API (.NET 10) with `Oracle.ManagedDataAccess.Core` (`23.8.0`), CORS configured for React dev server, and `/api/health`, `/api/health/db`, `/api/health/summary` endpoints. Verified with `dotnet build` (0 errors).
   - **Frontend (`web/`):** ReactJS + Vite health dashboard querying `/api/health/summary` with Vite proxy (`/api` → `http://localhost:5080`).
   - **Database (`db/init/01_init.sql`):** Oracle DB initialization script (`health_check_log` table).
   - **Infrastructure (`infra/aws/terraform/`):** Starter Terraform configuration for AWS ECR repositories.

4. **Learning-First Adjustment**
   - Removed pre-generated `Dockerfile`, `.dockerignore`, `docker-compose.yml`, and `.github/workflows/ci.yml` so you can author, build, debug, and learn them hands-on with guided assistance.

---

## Proposed Customizations (For Your Approval)

Based on this workflow, here are two customizations we could create in your workspace once you're ready:
1. **Skill: `devops-learning-coach`** — Guides you step-by-step when writing Dockerfiles, GitHub Actions, or Terraform configs *without* writing the full solution for you unless you ask, encouraging build-fail-fix learning.
2. **Skill: `ai-session-logger`** — Automatically appends a structured summary of each AI-assisted session to `docs/ai/`.
