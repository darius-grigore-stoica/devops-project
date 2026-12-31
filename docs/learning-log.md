# DevOps Learning Log

Use this file to document what you build, break, fix, and learn as you take applications from local development to AWS cloud deployment.

---

## Learning Roadmap

- [x] **Phase 1: Local 3-Tier Setup** — ReactJS, .NET 10 Web API, and Oracle DB
- [x] **Phase 2: Containerization** — Multi-stage Dockerfiles (`api`, `web`), Nginx reverse proxy, and `docker-compose.yml` (all 3 tiers green on `localhost:80`)
- [x] **Phase 3: App & Auth Slice** — Register / Login / Logout with Oracle `APP_USER`, PBKDF2 hashing, and in-memory JWT
- [x] **Phase 4: CI Pipeline** — GitHub Actions parallel `strategy.matrix` building & pushing to AWS ECR via OIDC
- [x] **Phase 5: AWS Deployment (EC2 Daily Deploy)** — EC2 + IAM Instance Profile + ECR pull + daily `cron` (live on the internet!)
- [ ] **Phase 6: Hardening & Scale / IaC** — HTTPS, Secrets Manager, ECS Fargate / ALB / RDS, and Terraform

---

## Journal Entries

### 2026-12-31 — Session 03: OIDC Fix, ECR Push & Live EC2 Deployment
- **Built:** Working parallel GitHub Actions → ECR push (`eu-north-1`), EC2 host with IAM Instance Profile (`AmazonEC2ContainerRegistryReadOnly`), expanded 20 GiB EBS volume, `docker-compose.prod.yml` pulling `:latest`, and daily `cron` auto-update. App is live and publicly accessible!
- **Debugged & Learned:**
  - IAM `Condition` operators are ANDed together (conflicting `StringEquals` + `StringLike` blocked OIDC even when `sub` matched).
  - Docker pre-push `HEAD` manifest check needs `ecr:BatchGetImage` + `ecr:GetDownloadUrlForLayer`.
  - `usermod -aG docker $USER` needs `newgrp docker` (or new SSH session) to activate.
  - Default 8 GiB EC2 EBS root volume fills up on `gvenzl/oracle-free`; expand via EBS Modify + `growpart` + `resize2fs`.
- **Details:** [session-03-ecr-push-and-ec2-deploy.md](ai/session-03-ecr-push-and-ec2-deploy.md)

### 2026-12-19 / 2026-12-31 — Session 02: Auth Vertical Slice & GitHub Actions → ECR (OIDC)
- **Built:** `APP_USER` Oracle table, `.NET 10` register/login/logout endpoints (PBKDF2 + JWT), React in-memory auth UI, AWS ECR repos in `eu-north-1`, IAM OIDC provider + `github-actions-ecr-push` role, and parallel `strategy.matrix` workflow in `.github/workflows/build-and-push.yml`.
- **Debugged & Learned:**
  - Oracle `gvenzl/oracle-free` mounts init scripts at `/container-entrypoint-initdb.d` and runs them as `SYS` in `CDB$ROOT` (requires `ALTER SESSION SET CONTAINER = FREEPDB1` + `CURRENT_SCHEMA = APPUSER`).
  - `ORA-12514` means Oracle listener is up while `FREEPDB1` is still booting.
  - Access tokens in React state don't appear in DevTools Application tab (XSS protection); inspect via Network tab.
  - GitHub Actions requires `permissions: id-token: write` for OIDC, `strategy.matrix` for DRY parallel builds, and exact matching of GitHub's immutable-ID `sub` claim (`owner@id/repo@id:ref:refs/heads/main`) in the IAM trust policy.
- **Details:** [session-02-auth-and-github-actions-ecr.md](ai/session-02-auth-and-github-actions-ecr.md)

### 2026-12-16 / 2026-12-17 — Session 01: Project Setup & Dockerization
- **Built:** `devops-project` monorepo, 3-tier health-check starter (`ReactJS` + `.NET 10` + `Oracle Free`), and containerized all 3 tiers with `docker-compose.yml`.
- **Debugged & Learned:**
  - `RUN` vs `ENTRYPOINT`/`CMD` in Dockerfiles (build time vs runtime).
  - Multi-stage builds (`sdk` → `aspnet`, `node` → `nginx`) and layer caching (`csproj`/`package.json` first).
  - `docker-compose.yml` YAML syntax (`ports` as `"HOST:CONTAINER"` strings, `environment` mapping vs list, service-name DNS).
  - Git `sha1` vs `sha256` object format when pushing to GitHub.
