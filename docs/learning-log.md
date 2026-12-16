# DevOps Learning Log

Use this file to document what you build, break, fix, and learn as you take applications from local development to AWS cloud deployment.

---

## Learning Roadmap

- [ ] **Phase 1: Local 3-Tier Setup** — Run ReactJS, .NET 10 Web API, and Oracle DB locally
- [ ] **Phase 2: Containerization** — Build Dockerfiles and orchestrate locally with Docker Compose
- [ ] **Phase 3: CI Pipeline** — Automate builds, linting, and tests with GitHub Actions
- [ ] **Phase 4: Infrastructure as Code (AWS)** — Provision VPC, ECR, ECS/EC2, and RDS for Oracle with Terraform
- [ ] **Phase 5: CD & Observability** — Deploy containers to AWS, configure secrets, logs, and health alerts

---

## Journal Entries

### 2026-12-16 — Project Initialization
- **Goal:** Set up `devops-project` workspace structure for multiple apps, configs, and documentation.
- **Stack Chosen:** ReactJS (Vite) + ASP.NET Core Web API (.NET 10) + Oracle Database, targeting AWS.
- **What's Created:**
  - Monorepo layout (`apps/`, `infra/`, `docs/`, `.github/workflows/`)
  - Minimal 3-tier health-check starter app (`apps/three-tier-starter`)
  - AWS Terraform starter templates (`infra/aws/terraform`)
- **Next Steps:**
  - Install Docker Desktop (if not yet installed) to run Oracle DB locally in a container.
  - Run `dotnet restore` and `npm install` inside `apps/three-tier-starter` and test the UI -> API -> DB health flow.
