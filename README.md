# Quit Smoking AI Platform

AI-assisted platform for analyzing smoking behavior, collecting smoking history, and generating personalized quit plans over user-selected time ranges.

## Project Overview

The application helps users:

- Track smoking events (cigarettes/day, frequency, and time of smoking)
- Define a statistics collection period
- Define a quit-plan execution period
- Receive AI-generated and adaptive plans to quit smoking
- Monitor adherence and recovery after relapse

## Technology Stack

- **Backend:** .NET 10 Web API, EF Core
- **Frontend:** Blazor WebAssembly
- **Database:** PostgreSQL
- **Authentication:** Internal auth (JWT) + optional Google SSO
- **DevOps:** Docker, Docker Compose
- **AI Integration:** Provider-agnostic LLM adapter behind application service interface

## Repository Structure

```text
.
├── .github/
│   └── workflows/
├── deploy/
│   └── docker/
├── docs/
│   ├── DOCKER-DEPLOYMENT.md      # Docker deployment guide
│   ├── implementation-task-list.md
│   ├── release-plan.md
│   └── user-stories.md
├── scripts/
├── src/
│   ├── backend/
│   │   ├── Dockerfile             # Backend Alpine-based Dockerfile
│   │   ├── QuitSmoking.Api/
│   │   ├── QuitSmoking.Application/
│   │   ├── QuitSmoking.Contracts/
│   │   ├── QuitSmoking.Domain/
│   │   └── QuitSmoking.Infrastructure/
│   ├── frontend/
│   │   ├── Dockerfile             # Frontend Nginx Alpine Dockerfile
│   │   ├── nginx.conf             # Nginx configuration
│   │   └── QuitSmoking.Web/
│   └── mobile/
├── tests/
│   └── backend/
│       ├── QuitSmoking.IntegrationTests/
│       └── QuitSmoking.UnitTests/
├── docker-compose.yml             # Docker Compose orchestration
└── .env.example                   # Environment variables template
```

## Getting Started

### Quick Start with Docker (Recommended)

1. **Clone and configure**
   ```bash
   git clone <repository-url>
   cd "Quit smoking"
   cp .env.example .env
   # Edit .env with your configuration
   ```

2. **Start all services**
   ```bash
   docker-compose up -d
   ```

3. **Access the application**
   - Frontend: http://localhost:8081
   - Backend API: http://localhost:8080

For detailed Docker deployment instructions, see [docs/DOCKER-DEPLOYMENT.md](docs/DOCKER-DEPLOYMENT.md).

### Local Development Setup

See the [Development Guide](docs/DOCKER-DEPLOYMENT.md#development-vs-production) for local development without Docker.

## Next Steps

Create solution/projects and wire up Docker Compose for API, frontend host, and PostgreSQL.
