# BookRecommender Proto

A full-stack book recommendation application with Angular frontend, .NET backend, PostgreSQL database, and AI-powered recommendations.

## Architecture

- **Frontend**: Angular 18+ application with modern UI
- **Backend**: .NET 9 Web API with Entity Framework Core
- **Database**: PostgreSQL 16 with flexible schema
- **AI Integration**: OpenAI API for intelligent book recommendations
- **Database Admin**: pgAdmin 4 for database management
- **Deployment**: Azure Static Web Apps + Container Apps (see `infra/README.md`)

## Quick Start (Local Development)

### Prerequisites

- **Docker & Docker Compose** - For containerized development
- **OpenAI API Key** - For AI recommendations (optional for basic functionality)
- **.NET 9 SDK** - For local API development
- **Node.js 18+** - For local UI development

### 1. Environment Setup

**Set OpenAI API Key (Optional):**
```powershell
# Option 1: Environment Variable
$env:OPENAI_API_KEY = "your-openai-api-key-here"

# Option 2: User Secrets (Recommended for development)
cd api/BookRecommenderApi
dotnet user-secrets set "OpenAI:ApiKey" "your-openai-api-key-here"
```

### 2. Run with Docker Compose

```powershell
# Build and start all services
docker-compose up -d --build

# View logs
docker-compose logs -f

# Stop services
docker-compose down
```

### 3. Access Applications

- **Frontend (Angular)**: http://localhost
- **Backend API**: http://localhost:8080
- **pgAdmin**: http://localhost:5050
- **PostgreSQL**: localhost:5432

## API Endpoints

### Health & Testing
- `GET /api/health` - Health check endpoint
- `GET /api/greet?name=YourName` - Test endpoint with database integration
- `POST /api/greet` - Test endpoint with JSON body
- `GET /api/greetings` - Retrieve all test greetings

### Book Recommendations *(Coming Soon)*
- `POST /api/recommendations` - Get AI-powered book recommendations
- `GET /api/books` - Browse book catalog
- `POST /api/books` - Add new books

## Database Access

### pgAdmin Web Interface
- **URL**: http://localhost:5050
- **Email**: `admin@bookrecommender.local`
- **Password**: `admin123`

**PostgreSQL Connection Settings (in pgAdmin):**
- **Host**: `postgres` (container name)
- **Port**: `5432`
- **Database**: `bookrecommender`
- **Username**: `postgres`
- **Password**: `postgres`

### Direct Database Connection
```powershell
# Using psql
psql -h localhost -p 5432 -U postgres -d bookrecommender

# Connection string for applications
Host=localhost;Port=5432;Database=bookrecommender;Username=postgres;Password=postgres
```

## Local Development

### Backend Development
```powershell
cd api/BookRecommenderApi
dotnet restore
dotnet run
# API will be available at: https://localhost:5001 or http://localhost:5000
```

### Frontend Development
```powershell
cd ui
npm install
npm start
# UI will be available at: http://localhost:4200
```

### Database Migrations
```powershell
cd api/BookRecommenderApi

# Create new migration
dotnet ef migrations add MigrationName

# Apply migrations
dotnet ef database update

# Remove last migration
dotnet ef migrations remove
```

## Docker Services

| Service | Container Name | Purpose | Health Check |
|---------|---------------|---------|-------------|
| **postgres** | `bookrecommender-postgres` | PostgreSQL 16 database | `pg_isready` |
| **backend** | `bookrecommender-backend` | .NET 9 Web API | `/api/health` |
| **frontend** | `bookrecommender-frontend` | Angular + Nginx | Static files |
| **pgadmin** | `bookrecommender-pgadmin` | Database admin UI | Web interface |

## Production Deployment

**For Azure deployment with CI/CD pipelines, see:**
```
infra/README.md - Complete Azure deployment guide
```

The infrastructure setup includes:
- Azure Static Web Apps for frontend
- Azure Container Apps for backend
- PostgreSQL Flexible Server
- GitHub Actions CI/CD
- Managed Identity authentication

## Troubleshooting

**Container issues:**
```powershell
# View container status
docker-compose ps

# View logs
docker-compose logs [service-name]

# Restart specific service
docker-compose restart [service-name]

# Clean rebuild
docker-compose down -v; docker-compose up -d --build
```

**Database connection issues:**
- Ensure PostgreSQL container is healthy: `docker-compose ps`
- Check connection strings in `docker-compose.yml`
- Verify database exists: Connect via pgAdmin

**OpenAI API issues:**
- Verify API key is set correctly
- Check API key has sufficient credits
- Monitor backend logs for API errors
