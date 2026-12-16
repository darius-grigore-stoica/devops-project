# DevOps Project Hub

A personal DevOps workspace for building multi-tier applications, managing infrastructure and CI/CD configurations, and documenting hands-on cloud learning on **AWS**.

## Repository Structure

```text
devops-project/
├── .github/
│   └── workflows/          # CI/CD pipelines (GitHub Actions)
├── apps/
│   └── three-tier-starter/ # ReactJS + ASP.NET Core (.NET 10) + Oracle DB starter
│       ├── api/            # ASP.NET Core Web API (.NET 10)
│       ├── web/            # ReactJS + Vite frontend
│       ├── db/             # Oracle SQL initialization scripts
│       └── docker-compose.yml
├── docs/
│   ├── architecture.md     # 3-tier architecture & AWS deployment plan
│   └── learning-log.md     # DevOps learning journal & milestones
├── infra/
│   └── aws/
│       └── terraform/      # AWS Infrastructure-as-Code starter (VPC, ECR, ECS, RDS)
├── .gitignore
└── README.md
```

## Starter Application (`apps/three-tier-starter`)

A minimal 3-tier health-check application designed to validate end-to-end connectivity across:
1. **Presentation Tier:** ReactJS (Vite) UI
2. **Application Tier:** ASP.NET Core Web API (.NET 10)
3. **Data Tier:** Oracle Database (local container via Docker Compose, or Amazon RDS for Oracle on AWS)

### Quick Start (Local Development)

1. **Start Oracle Database** (requires Docker):
   ```powershell
   cd apps/three-tier-starter
   docker compose up -d oracle-db
   ```
2. **Run the .NET 10 API**:
   ```powershell
   cd apps/three-tier-starter/api
   dotnet run
   ```
3. **Run the ReactJS Frontend**:
   ```powershell
   cd apps/three-tier-starter/web
   npm install
   npm run dev
   ```

See [apps/three-tier-starter/README.md](apps/three-tier-starter/README.md) for detailed configuration and troubleshooting.
