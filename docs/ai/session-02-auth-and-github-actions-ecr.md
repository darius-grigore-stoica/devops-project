# Session 02 — Auth Vertical Slice & GitHub Actions → AWS ECR (OIDC)

- **Date:** 2026-12-19 → 2026-12-31
- **Status:** CI pipeline (`build-and-push` matrix) building & authenticating to AWS ECR in `eu-north-1`
- **Session Goal:** Implement working Register / Login / Logout locally against Oracle, then build a GitHub Actions pipeline that builds and pushes `api` and `web` images to Amazon ECR using OIDC.

---

## What Was Built / Changed
- **Database (`apps/three-tier-starter/db/init/02_users.sql`):**
  - Added `APP_USER` table (`USER_ID`, unique `EMAIL`, `PASSWORD_HASH`, `TIME_ZONE`, `CREATED_AT`).
  - Added `ALTER SESSION SET CONTAINER = FREEPDB1;` and `ALTER SESSION SET CURRENT_SCHEMA = APPUSER;`.
- **.NET 10 API (`apps/three-tier-starter/api/Program.cs`):**
  - Added `POST /api/v1/auth/register` (PBKDF2 salted hashing, handles `ORA-00942` / `ORA-00001` duplicate email -> `409 Conflict`).
  - Added `POST /api/v1/auth/login` (constant-time hash check, 15-min signed HMAC-SHA256 JWT).
  - Added `POST /api/v1/auth/logout`.
- **React UI (`apps/three-tier-starter/web/src/App.jsx`):**
  - Added Register / Login / Logout form keeping the JWT access token strictly **in memory** (React `useState`, not `localStorage`).
- **Docker Compose (`apps/three-tier-starter/docker-compose.yml`):**
  - Fixed `db` volume mount from `./db/init:/02_users.sql` to `./db/init:/container-entrypoint-initdb.d`.
- **AWS (Stockholm `eu-north-1`, account `988436492975`):**
  - Created private ECR repos `daily-word-api` and `daily-word-web` (AES-256 encryption).
  - Added IAM OIDC Identity Provider (`token.actions.githubusercontent.com`, audience `sts.amazonaws.com`).
  - Created IAM role `github-actions-ecr-push` with minimal ECR push permissions + exact OIDC trust policy.
- **GitHub Actions (`.github/workflows/build-and-push.yml`):**
  - Evolved from single-job draft → 2-stage artifact-passing draft → parallel `strategy.matrix` (`api` & `web` building and pushing concurrently).

---

## Key Concepts & Bugs Debugged
1. **Oracle init scripts in `gvenzl/oracle-free`:**
   - Init scripts only execute when mounted to `/container-entrypoint-initdb.d` and only on a **fresh** DB volume.
   - Scripts run as **`SYS` inside `CDB$ROOT`**, so you must run `ALTER SESSION SET CONTAINER = FREEPDB1;` and `ALTER SESSION SET CURRENT_SCHEMA = APPUSER;` first (otherwise `ORA-00942` on `APPUSER.APP_USER`).
2. **Oracle startup timing (`ORA-12514`):**
   - Listener responds on port `1521` before `FREEPDB1` finishes registering; wait for `DATABASE IS READY TO USE!`.
3. **In-memory JWT vs. `localStorage`:**
   - Keeping access tokens in React state prevents XSS theft via `localStorage.getItem()`; DevTools **Application** tab stays empty, while the token is visible in the **Network** tab response.
4. **GitHub Actions YAML & parallelism:**
   - `steps:` must live inside a job with `runs-on:`.
   - `run: |` takes plain shell lines (not YAML `- ` list items), and the first command must start on the next line.
   - Jobs run in parallel by default; `strategy.matrix` with `fail-fast: false` avoids duplicating YAML while building `api` and `web` concurrently.
5. **AWS OIDC debugging (`sts:AssumeRoleWithWebIdentity`):**
   - `permissions: id-token: write` is required so GitHub issues the OIDC token (otherwise `Credentials could not be loaded`).
   - **Permissions policy** = what the role can do; **Trust policy** = who can assume it.
   - Missing OIDC Identity Provider in IAM blocks all `AssumeRoleWithWebIdentity` calls.
   - **Huge catch — GitHub immutable owner/repo IDs in `sub`:**
     Decoding the actual JWT claims revealed:
     ```json
     "sub": "repo:darius-grigore-stoica@74983937/devops-project@1499897759:ref:refs/heads/main"
     ```
     Matching the exact `sub` with `StringEquals` fixed the trust policy and is even more secure than a wildcard.

---

## Next Session Plan
1. Remove the temporary `Debug OIDC claims` step once both parallel matrix jobs are green.
2. Verify `daily-word-api` and `daily-word-web` images in AWS ECR (`eu-north-1`).
3. Set up the **EC2 instance** with an IAM Instance Profile (`AmazonEC2ContainerRegistryReadOnly`), `docker-compose.prod.yml`, and daily `cron` (or SSM) deploy pulling `:latest`.
4. Discuss scalability, reliability, security/confidentiality (KMS, HTTPS, secrets, Oracle VPD isolation), and cloud architecture.
