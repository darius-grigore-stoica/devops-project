# 3-Tier Architecture & AWS Deployment Guide

## Logical Architecture

```text
[ User Browser ]
       │  HTTPS
       ▼
[ Tier 1: Web UI ]  ReactJS (Vite build served via Nginx / CloudFront + S3 / ECS)
       │  REST (JSON over HTTP/HTTPS, /api/*)
       ▼
[ Tier 2: App API ] ASP.NET Core Web API (.NET 10) on ECS Fargate or EC2
       │  Oracle Managed Data Access (TCP 1521)
       ▼
[ Tier 3: Database ] Oracle Database (Local Docker Free / Amazon RDS for Oracle)
```

## Health-Check Flow (`three-tier-starter`)

1. The React UI periodically (or on click) calls `GET /api/health` and `GET /api/health/db` on the .NET API.
2. `GET /api/health` confirms the .NET API process is alive and returns environment metadata.
3. `GET /api/health/db` opens a connection to Oracle Database using `Oracle.ManagedDataAccess.Core`, runs `SELECT 1 FROM DUAL`, and reports connectivity status and latency (or a clear diagnostic message if Oracle is unreachable/unconfigured).

## Mapping Local Components to AWS

| Tier | Local Dev | AWS Target Option |
| :--- | :--- | :--- |
| **Frontend (React)** | Vite dev server / Nginx container | Amazon S3 + CloudFront, or Nginx container on ECS Fargate |
| **Backend (.NET 10)** | `dotnet run` / Docker container | Amazon ECS (Fargate) behind an Application Load Balancer (ALB) |
| **Database (Oracle)** | `gvenzl/oracle-free` container | Amazon RDS for Oracle (in private subnets) |
| **Container Registry** | Local Docker images | Amazon ECR |
| **Secrets & Config** | `.env` / `appsettings.Development.json` | AWS Secrets Manager + Systems Manager Parameter Store |
| **CI/CD** | Local scripts | GitHub Actions (with OIDC role for AWS) |
| **IaC** | `infra/aws/terraform/` | Terraform with S3 remote state |

> **Cost Tip for Learning on AWS:** Amazon RDS for Oracle does not qualify for the AWS Free Tier in most configurations (and Oracle Enterprise/SE2 licensing/instance costs can add up). While learning, test Oracle locally in Docker, and on AWS only spin up RDS for Oracle when actively testing—remember to run `terraform destroy` when finished!
