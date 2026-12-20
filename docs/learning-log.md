# DevOps Learning Log

Use this file to document what you build, break, fix, and learn as you take applications from local development to AWS cloud deployment.

---

## Learning Roadmap

- [x] **Phase 1: Local 3-Tier Setup** — ReactJS, .NET 10 Web API, and Oracle DB
- [x] **Phase 2: Containerization** — Multi-stage Dockerfiles (`api`, `web`), Nginx reverse proxy, and `docker-compose.yml` (all 3 tiers green on `localhost:80`)
- [ ] **Phase 3: App & Tests** — Simple CRUD endpoints + unit tests
- [ ] **Phase 4: CI Pipeline** — Automate builds and tests with GitHub Actions (`ci.yml`)
- [ ] **Phase 5: AWS Deployment (UI)** — ECR, ECS Fargate, ALB, and RDS for Oracle
- [ ] **Phase 6: Infrastructure as Code** — Recreate AWS infrastructure with Terraform

---

## Journal Entries

### 2026-12-16 / 2026-12-17 — Session 01: Project Setup & Dockerization
- **Built:** `devops-project` monorepo, 3-tier health-check starter (`ReactJS` + `.NET 10` + `Oracle Free`), and containerized all 3 tiers with `docker-compose.yml`.
- **Debugged & Learned:**
  - `RUN` vs `ENTRYPOINT`/`CMD` in Dockerfiles (build time vs runtime).
  - Multi-stage builds (`sdk` → `aspnet`, `node` → `nginx`) and layer caching (`csproj`/`package.json` first).
  - `docker-compose.yml` YAML syntax (`ports` as `"HOST:CONTAINER"` strings, `environment` mapping vs list, service-name DNS).
  - Git `sha1` vs `sha256` object format when pushing to GitHub.
