# BookRecommender Proto - Infrastructure Setup

This directory contains infrastructure scripts to deploy the complete BookRecommender Proto application stack to Azure using GitHub Actions and managed identity authentication.

## Architecture Overview

```mermaid
graph TB
    subgraph "Frontend"
        UI[Angular UI]
        SWA[Azure Static Web App]
    end
    
    subgraph "Backend API"
        API[.NET 9.0 Web API]
        CA[Azure Container App]
        PG[(PostgreSQL Flexible Server)]
        OpenAI[OpenAI API]
    end
    
    subgraph "CI/CD"
        GH[GitHub Repository]
        GA[GitHub Actions]
        MI[Managed Identity]
        GHCR[GitHub Container Registry]
    end
    
    UI --> SWA
    API --> CA
    API --> PG
    API --> OpenAI
    GH --> GA
    GA --> MI
    GA --> SWA
    GA --> CA
    GA --> GHCR
    CA --> GHCR
    
    UI -.->|HTTPS| API
```

### Components

- **Frontend**: Angular 18+ application hosted on Azure Static Web Apps
- **Backend API**: .NET 9.0 Web API with Entity Framework Core, hosted on Azure Container Apps
- **Database**: PostgreSQL Flexible Server with automatic backups
- **AI Integration**: OpenAI API for book recommendations
- **Container Registry**: GitHub Container Registry for Docker images
- **Authentication**: Azure Managed Identity with OIDC federation

## Prerequisites

Before running the setup scripts, ensure you have:

- **Azure CLI** installed and logged in (`az login`)
- **GitHub CLI** installed and logged in (`gh auth login`) 
- **jq** installed for JSON processing
- **Azure subscription** with contributor access
- **GitHub repository** access with secrets management permissions

##  Setup Instructions

**IMPORTANT**: These scripts must be run in the exact order specified below. Running them out of order will cause deployment failures.

### Prerequisites Setup

#### 1. Configure OpenAI API Key

Before running any scripts, ensure your OpenAI API key is available. The setup script will automatically detect it from:

**Option A: .NET User Secrets (Recommended)**
```powershell
# Navigate to the API project directory
cd BookRecommender_proto/api/BookRecommenderApi

# Set the OpenAI API key in user secrets
dotnet user-secrets set "OpenAI:ApiKey" "your-openai-api-key-here"

# Verify it was set
dotnet user-secrets list
```

**Option B: Environment Variable**
```powershell
# Set environment variable
$env:OPENAI_API_KEY = "your-openai-api-key-here"
```

### Step 1: Setup Azure Infrastructure

```powershell
cd BookRecommender_proto/infra/scripts
.\Setup-Azure.ps1
```

**Creates:**
- Resource Group: `rg-bookrecommender-proto`
- Managed Identity: `id-bookrecommender-github`  
- OIDC federation for GitHub Actions
- PostgreSQL Flexible Server with database
- Azure Static Web App placeholder
- Configuration file: `../config/azure-config.json`

### Step 2: Deploy Container Infrastructure

```powershell
.\Deploy-ContainerApp.ps1
```

**Creates:**
- Container Apps Environment
- Log Analytics Workspace  
- Container App for .NET API
- PostgreSQL connection configuration
- HTTPS ingress with auto-scaling
- Health checks and monitoring

### Step 3: Setup GitHub Secrets

```powershell
.\Setup-GitHubSecrets.ps1
```

**Creates GitHub Secrets:**
- `BOOKRECOMMENDER_PROTO_AZURE_CLIENT_ID`
- `BOOKRECOMMENDER_PROTO_AZURE_TENANT_ID`
- `BOOKRECOMMENDER_PROTO_AZURE_SUBSCRIPTION_ID`
- `BOOKRECOMMENDER_PROTO_AZURE_RESOURCE_GROUP`
- `BOOKRECOMMENDER_PROTO_POSTGRES_CONNECTION_STRING`
- `BOOKRECOMMENDER_PROTO_OPENAI_TOKEN` (if OpenAI key found)
- `AZURE_STATIC_WEB_APPS_API_TOKEN`

**Note:** The script automatically:
- Searches for your project file with UserSecretsId
- Extracts the OpenAI API key from user secrets
- Retrieves the Static Web App deployment token
- Handles existing secrets gracefully (use `-Force` to overwrite)

### Step 4: Manual Pipeline Execution

**⚠️ Automatic triggers have been disabled.** You must manually trigger deployments:

1. **Build & Deploy API:**
   - Go to GitHub Actions
   - Run "BookRecommender Proto - Build API"
   - Wait for completion
   - Run "BookRecommender Proto - Deploy API"

2. **Build & Deploy UI:**
   - Run "BookRecommender Proto - Build UI"
   - Wait for completion  
   - Run "BookRecommender Proto - Deploy UI"

**Why manual execution?**
- Ensures proper infrastructure setup before deployment
- Prevents failed deployments due to missing resources
- Gives you control over when deployments happen

## 📁 Directory Structure

```
infra/
├── scripts/
│   ├── Setup-Azure.ps1          # 1️⃣ Create Azure resources & PostgreSQL
│   ├── Deploy-ContainerApp.ps1  # 2️⃣ Create Container Apps environment
│   ├── Setup-GitHubSecrets.ps1  # 3️⃣ Create GitHub secrets (auto-detects OpenAI key)
│   └── Teardown-Azure.ps1       # 🗑️ Delete all resources
├── config/
│   └── azure-config.json        # Generated configuration (auto-created)
└── README.md                    # This file

api/
└── BookRecommenderApi/
    ├── BookRecommenderApi.csproj # Contains UserSecretsId
    ├── Dockerfile               # Container definition
    └── ...                      # API source code

ui/
├── src/                         # Angular application
├── package.json                 # Node.js dependencies
└── ...                          # UI source code
```

## 🔧 Configuration

### Azure Resources

| Resource | Name | Purpose |
|----------|------|---------|
| Resource Group | `rg-bookrecommender-proto` | Container for all resources |
| Managed Identity | `id-bookrecommender-github` | OIDC authentication for GitHub |
| Static Web App | `swa-bookrecommender-ui` | Hosts the Angular application |
| Container App | `bookrecommender-api` | Hosts the .NET API |
| Container Environment | `cae-bookrecommender` | Container Apps runtime environment |
| PostgreSQL Server | `pg-bookrecommender-*` | Database server (auto-named) |
| Log Analytics | `log-bookrecommender` | Logging and monitoring |
| Container Registry | GitHub Container Registry | Docker image storage |

### GitHub Secrets

| Secret Name | Description | Auto-Generated |
|-------------|-------------|----------------|
| `BOOKRECOMMENDER_PROTO_AZURE_CLIENT_ID` | Managed Identity Client ID | ✅ |
| `BOOKRECOMMENDER_PROTO_AZURE_TENANT_ID` | Azure AD Tenant ID | ✅ |
| `BOOKRECOMMENDER_PROTO_AZURE_SUBSCRIPTION_ID` | Azure Subscription ID | ✅ |
| `BOOKRECOMMENDER_PROTO_AZURE_RESOURCE_GROUP` | Resource Group Name | ✅ |
| `BOOKRECOMMENDER_PROTO_POSTGRES_CONNECTION_STRING` | PostgreSQL connection string | ✅ |
| `BOOKRECOMMENDER_PROTO_OPENAI_TOKEN` | OpenAI API key | ✅ (if found) |
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | Static Web Apps deployment token | ✅ |

## 🔄 Deployment Workflows

### API Deployment Pipeline

**Build Workflow** (`bookrecommender-proto-api-build.yml`):
1. **Build & Test** - .NET 9.0 build and unit tests
2. **Docker Build** - Creates container image
3. **Security Scan** - Trivy container security scan
4. **Push to Registry** - Uploads to GitHub Container Registry

**Deploy Workflow** (`bookrecommender-proto-api-deploy.yml`):
1. **Azure Login** - Uses managed identity
2. **Container Update** - Updates Container App with new image
3. **Configuration** - Sets PostgreSQL connection, OpenAI key, CORS
4. **Health Check** - Verifies deployment success

### UI Deployment Pipeline

**Build Workflow** (`bookrecommender-proto-ui-build.yml`):
1. **Build & Test** - Angular build on Node.js 20.x and 22.x
2. **Lint & Test** - Code quality checks
3. **Production Build** - Optimized build for deployment
4. **Artifact Upload** - Stores build files for 30 days

**Deploy Workflow** (`bookrecommender-proto-ui-deploy.yml`):
1. **Azure Login** - Uses managed identity
2. **Config Generation** - Creates runtime config with API URL
3. **Deploy to SWA** - Uploads to Azure Static Web Apps
4. **Health Check** - Verifies deployment success

### Workflow Triggers

**Automatic triggers are DISABLED by design:**
- No automatic push triggers
- No automatic workflow chaining
- **Manual dispatch only** via GitHub Actions UI

**Why manual execution?**
- Ensures infrastructure is properly set up first
- Prevents deployment failures
- Gives you full control over deployments

## Cleanup

To remove all Azure resources:

```powershell
.\Teardown-Azure.ps1
```

**Warning:** This permanently deletes all resources. Type `DELETE` to confirm.

## Troubleshooting

### Common Issues

**Issue:** `No OpenAI API key available`
**Solution:** 
- Set OpenAI key in user secrets: `dotnet user-secrets set "OpenAI:ApiKey" "your-key"`
- Or set environment variable: `$env:OPENAI_API_KEY = "your-key"`
- Run Setup-GitHubSecrets.ps1 again

**Issue:** `UserSecretsProject not found`
**Solution:** The script auto-detects project files. Ensure your `.csproj` contains `<UserSecretsId>`

**Issue:** Workflow fails with authentication error
**Solution:** 
- Verify GitHub secrets are correctly set
- Check managed identity has proper permissions
- Ensure OIDC federation is configured

**Issue:** Container App deployment fails
**Solution:**
- Run Deploy-ContainerApp.ps1 before API deployment
- Check Container Apps Environment exists
- Verify PostgreSQL connection string is valid

**Issue:** Static Web App not found
**Solution:** 
- Run Setup-Azure.ps1 first to create SWA
- Check Azure portal for resource creation
- Verify deployment token in GitHub secrets

**Issue:** API can't connect to database
**Solution:**
- Check PostgreSQL firewall allows Azure services
- Verify connection string format
- Check Container App environment variables

### Verification Commands

```powershell
# Check all Azure resources
az resource list -g rg-bookrecommender-proto --output table

# Check specific resources
az containerapp list -g rg-bookrecommender-proto -o table
az postgres flexible-server list -g rg-bookrecommender-proto -o table
az staticwebapp list -g rg-bookrecommender-proto -o table

# Check GitHub secrets
gh secret list -R kiki-sen/proto

# Check workflow runs
gh run list --workflow="BookRecommender Proto - Build API"
gh run list --workflow="BookRecommender Proto - Deploy API"
gh run list --workflow="BookRecommender Proto - Build UI"
gh run list --workflow="BookRecommender Proto - Deploy UI"

# Check OpenAI key in user secrets
cd BookRecommender_proto/api/BookRecommenderApi
dotnet user-secrets list

# Test API health
curl https://your-api-url/api/health

# Test UI deployment
curl https://your-static-web-app-url
```

## Additional Resources

- [Azure Static Web Apps Documentation](https://docs.microsoft.com/en-us/azure/static-web-apps/)
- [GitHub Actions for Azure](https://github.com/Azure/actions)
- [Azure CLI Reference](https://docs.microsoft.com/en-us/cli/azure/)
- [GitHub CLI Documentation](https://cli.github.com/)

## Support

For issues with this infrastructure setup, check:
1. Azure Portal for resource status
2. GitHub Actions logs for deployment issues  
3. Azure Static Web Apps logs for runtime issues

---