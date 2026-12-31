# Session 03 — OIDC Fix, ECR Push & EC2 Deployment (Live on Internet)

- **Date:** 2026-12-31
- **Status:** End-to-end CI/CD pipeline verified live on EC2 (`eu-north-1`), then all billable AWS resources torn down cleanly to avoid charges
- **Session Goal:** Resolve the GitHub Actions → AWS ECR OIDC authentication error, verify images in ECR, launch an EC2 instance, pull and run the stack, and configure daily updates.

---

## What Was Built / Changed
- **IAM Trust Policy (`github-actions-ecr-push`):**
  - Removed the conflicting `StringLike` condition block and kept a single `StringEquals` matching the exact immutable-ID `sub` claim:
    `"repo:darius-grigore-stoica@74983937/devops-project@1499897759:ref:refs/heads/main"`
- **IAM Permissions Policy (`github-actions-ecr-push`):**
  - Added `ecr:BatchGetImage` and `ecr:GetDownloadUrlForLayer` so Docker's pre-push `HEAD` manifest check succeeds.
- **EC2 (`eu-north-1`, Ubuntu 24.04):**
  - Attached IAM Instance Profile (`ec2-ecr-pull` with `AmazonEC2ContainerRegistryReadOnly`).
  - Expanded root EBS volume from 8 GiB → 20 GiB and resized the filesystem online (`growpart` + `resize2fs`).
  - Installed Docker, Compose plugin, and AWS CLI; deployed `~/app/docker-compose.prod.yml` pulling `:latest` from ECR.
  - Added `~/app/deploy.sh` + daily `cron` job (`0 3 * * *`) for automated latest pulls.

---

## Issues Hit & How We Fixed Them
1. **`Not authorized to perform sts:AssumeRoleWithWebIdentity` (even after updating `sub`)**
   - **Cause:** IAM `Condition` operators are **ANDed** together. Both `StringEquals` (with `@ID`s) and the old `StringLike` (without `@ID`s) were present, so the policy always evaluated to `FALSE`.
   - **Fix:** Deleted the `StringLike` block so only `StringEquals` remained.
2. **`403 Forbidden` on `HEAD .../v2/daily-word-api/manifests/sha256:...`**
   - **Cause:** Docker checks whether the manifest already exists before pushing, which requires `ecr:BatchGetImage` (and `ecr:GetDownloadUrlForLayer`).
   - **Fix:** Added both actions to the role's inline ECR permissions policy.
3. **ECR Console showed "No repositories"**
   - **Cause:** Wrong AWS region selected in the console dropdown.
   - **Fix:** Switched region to **Europe (Stockholm) `eu-north-1`**.
4. **`permission denied while trying to connect to the Docker daemon socket`**
   - **Cause:** `sudo usermod -aG docker $USER` only takes effect in a new shell session.
   - **Fix:** Ran `newgrp docker` (or logged out and back in).
5. **`no space left on device` while extracting `gvenzl/oracle-free`**
   - **Cause:** Default 8 GiB EC2 root volume is too small for Oracle Free + API + Web + OS.
   - **Fix:** Modified EBS volume in AWS Console to 20 GiB, then ran `sudo growpart /dev/nvme0n1 1 && sudo resize2fs /dev/nvme0n1p1`.

---

## Next Session Plan (Milestone 3)
1. Remove the temporary `Debug OIDC claims` step from `.github/workflows/build-and-push.yml`.
2. Copy/run `02_users.sql` on EC2 if testing Register/Login in production.
3. Discuss **scalability, reliability, security & confidentiality**:
   - HTTPS/TLS (ALB or Caddy/Nginx + Certbot)
   - Moving hardcoded passwords & JWT secrets to AWS Secrets Manager / SSM Parameter Store
   - Private subnets, least-privilege Security Groups, KMS encryption
   - ECS Fargate + RDS for Oracle + Terraform (Infrastructure as Code)
