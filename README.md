# Quit Smoking AI Platform

AI-assisted platform for analyzing smoking behavior, collecting smoking history, and generating personalized quit plans over user-selected time ranges.

## Project Overview

This application helps users understand their smoking patterns and successfully quit through a structured, AI-powered approach. The platform combines detailed habit tracking with adaptive cessation plans to improve quit success outcomes.

**Key Capabilities:**

- **Habit Analysis**: Track smoking events with time and quantity to identify patterns
- **Baseline Statistics**: Analyze cigarettes/day, frequency, and peak smoking times
- **Flexible Planning**: Define custom collection and quit-plan periods
- **AI-Generated Plans**: Receive personalized quit plans based on actual smoking behavior
- **Adaptive Coaching**: Plans automatically adjust based on adherence and relapses
- **Progress Tracking**: Monitor reduction progress against baseline metrics
- **Task Management**: Complete daily plan tasks with adherence monitoring
- **Relapse Support**: Log relapse events with preserved history and plan adjustments

## Technology Stack

- **Backend:** ASP.NET Core 9.0 Web API
- **ORM:** Entity Framework Core 9.0 with PostgreSQL provider
- **Frontend:** Blazor WebAssembly (.NET 9)
- **Database:** PostgreSQL 16 (Alpine)
- **Authentication:** JWT with refresh token rotation
- **Testing:** xUnit 2.8.2 (91 integration tests, comprehensive unit test coverage)
- **Containerization:** Docker with Alpine-based images
- **Orchestration:** Docker Compose 3.8
- **Web Server:** Nginx (frontend static files)
- **AI Integration:** Provider-agnostic LLM adapter with deterministic fallback
- **CI/CD:** GitHub Actions

## Repository Structure

```text
.
├── .github/
│   └── workflows/
├── docs/
│   ├── DOCKER-DEPLOYMENT.md      # Docker deployment guide
│   ├── implementation-task-list.md
│   ├── feature-roadmap.md
│   ├── technical-architecture.md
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
   # Edit .env with your configuration (JWT_SECRET, POSTGRES_PASSWORD)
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

## Implemented Features

### ✅ Authentication & User Management (Epic A)
- **US-A1**: Email/password registration with validation
- **US-A2**: JWT-based login with refresh token rotation
- ⏸️ **US-A3**: Google OAuth integration (optional, not yet implemented)

### ✅ Smoking History Collection (Epic B)
- **US-B1**: Quick-log smoking events with timestamp and count
- **US-B2**: View daily and period history with aggregations
- **US-B3**: Edit and delete smoking events with ownership validation

### ✅ Time Range Configuration (Epic C)
- **US-C1**: Select statistics collection window
- **US-C2**: Select quit plan window with validation

### ✅ Statistics and Insights (Epic D)
- **US-D1**: Baseline statistics dashboard (avg cigarettes/day, frequency, peak times)
- **US-D2**: Progress comparison against baseline with reduction percentages

### ✅ AI Quit Plan Generation (Epic E)
- **US-E1**: Generate initial AI-powered quit plan from smoking data
- **US-E2**: Review and accept generated plans
- **US-E3**: Automatic plan regeneration after relapse (≥3) or low adherence (<40%)

### ✅ Plan Execution (Epic F)
- **US-F1**: Complete daily plan tasks with date-based checklist
- **US-F2**: Log relapse events with preserved history
- ⏸️ **US-F3**: Adherence summary view (not yet implemented)

### ⏸️ Notifications & Engagement (Epic G - Not Started)
- **US-G1**: Risk-time reminder notifications
- **US-G2**: Missed-log prompt notifications

### ⏸️ Privacy & Admin (Epic H - Not Started)
- **US-H1**: Personal data export
- **US-H2**: Account and data deletion
- **US-H3**: Admin system health dashboard

## Test Coverage

- **Integration Tests**: 91 passing tests covering all API endpoints
- **Unit Tests**: Comprehensive coverage for business logic, triggers, and validation
- **CI Pipeline**: Automated testing on GitHub Actions

## Architecture

The project follows **Clean Architecture** principles with clear separation of concerns:

- **Domain Layer**: Core business entities and logic
- **Application Layer**: Use cases, services, and business rules
- **Infrastructure Layer**: Data access, external integrations, persistence
- **API Layer**: HTTP endpoints, request/response contracts
- **Web Layer**: Blazor WebAssembly SPA

Key patterns:
- Repository pattern for data access
- CQRS-lite for read/write separation
- Domain-driven design with rich domain models
- Dependency injection throughout

For detailed architecture documentation, see [docs/technical-architecture.md](docs/technical-architecture.md).

## Future Roadmap

### Release 0.2 — Adaptive Coaching (Partial)
- ✅ AI plan re-generation based on adherence and relapse events
- ⏸️ Enhanced analytics (craving windows, trigger clusters)
- ⏸️ Notifications engine (email/in-app)
- ⏸️ Google SSO integration

### Release 0.3 — Engagement & Privacy
- ⏸️ Adherence summary and streak tracking
- ⏸️ Risk-time alerts and missed-log prompts
- ⏸️ GDPR compliance features (data export, account deletion)
- ⏸️ Admin dashboard for system health

For complete roadmap details, see [docs/feature-roadmap.md](docs/feature-roadmap.md).

## Documentation

- **[User Stories](docs/user-stories.md)**: Complete backlog with acceptance criteria
- **[Implementation Tasks](docs/implementation-task-list.md)**: Detailed task breakdown and status
- **[Technical Architecture](docs/technical-architecture.md)**: System design and patterns
- **[Feature Roadmap](docs/feature-roadmap.md)**: Product vision and phased releases
- **[Docker Deployment](docs/DOCKER-DEPLOYMENT.md)**: Production deployment guide
- **[Docker Configuration](docs/DOCKER-CONFIGURATION.md)**: Technical Docker setup reference

## Contributing

This is a learning/demonstration project. Contributions are welcome for:
- Additional test coverage
- UI/UX improvements
- Performance optimizations
- Documentation enhancements

## Development Status

**Current Phase**: Post-MVP — Core features complete, adaptive coaching partially implemented

**Latest Milestone**: US-E3 (Plan Adjustment System) — Completed with comprehensive test coverage

**Next Priority**: US-F3 (Adherence Summary) or Epic G (Notifications)

## License

[Specify license here]
