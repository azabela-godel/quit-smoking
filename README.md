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
├── scripts/
├── src/
│   ├── backend/
│   │   ├── QuitSmoking.Api/
│   │   ├── QuitSmoking.Application/
│   │   ├── QuitSmoking.Contracts/
│   │   ├── QuitSmoking.Domain/
│   │   └── QuitSmoking.Infrastructure/
│   ├── frontend/
│   │   └── QuitSmoking.Web/
│   └── mobile/
└── tests/
    └── backend/
        ├── QuitSmoking.IntegrationTests/
        └── QuitSmoking.UnitTests/
```

## Next Step

Create solution/projects and wire up Docker Compose for API, frontend host, and PostgreSQL.
