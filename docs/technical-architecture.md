# Technical Architecture — AI-Assisted Quit Smoking Application

## 1) Architecture Overview

- **Frontend:** Blazor WebAssembly (SPA)
- **Backend:** .NET 10 Web API
- **Persistence:** PostgreSQL + EF Core
- **Authentication:** Internal JWT auth + optional Google OAuth2/OIDC
- **AI Integration:** External LLM provider behind a domain service abstraction
- **DevOps:** Docker + Docker Compose
- **Future Channel:** Mobile frontend consuming same REST APIs

Architecture style: modular monolith with clean boundaries and API-first contracts for future mobile client parity.

## 2) High-Level Components

### Frontend (Blazor WebAssembly)

- Authentication UI and token/session management.
- Habit logging flows (event-based and daily summary).
- Date-range selection for:
  - Statistics collection window
  - Quit-plan execution window
- Dashboard for trends and adherence.
- Plan execution UI (daily checklist, relapse logging).

### Backend (.NET 10 Web API)

Core modules:

1. **Identity Module**
   - Internal user auth
   - Google SSO federation (optional)
   - Token issuing/refresh/revocation

2. **Habit Tracking Module**
   - Smoking event recording
   - Daily aggregations
   - Collection-period data retrieval

3. **Analytics Module**
   - Time-series and time-of-day statistics
   - Baseline profile generation for AI planner

4. **Quit Planning Module**
   - AI prompt composition from user statistics
   - Plan generation and schema validation
   - Plan versioning + re-planning logic

5. **Adherence Module**
   - Daily task completion
   - Relapse events
   - Progress scoring

6. **Notification Module**
   - Reminder scheduling (risk windows, missed logs)

7. **Admin/Operations Module**
   - Audit trail
   - Feature flags
   - AI invocation logs

### Data Layer

- EF Core DbContext with migration-based schema evolution.
- PostgreSQL indices optimized for user/time-range queries.
- Outbox table for reliable async events (optional in MVP, recommended by 0.2).

## 3) Logical Layering (Backend)

- **Presentation:** Controllers / minimal APIs, DTOs, auth policies
- **Application:** Use-cases, command/query handlers, orchestration
- **Domain:** Entities, value objects, domain rules
- **Infrastructure:** EF Core repositories, external AI provider, email/notification providers

Recommended project layout:

- `src/QuitSmoking.Api`
- `src/QuitSmoking.Application`
- `src/QuitSmoking.Domain`
- `src/QuitSmoking.Infrastructure`
- `src/QuitSmoking.Contracts`
- `tests/QuitSmoking.UnitTests`
- `tests/QuitSmoking.IntegrationTests`

## 4) Data Model (Core Entities)

- `User`
  - Id, Email, PasswordHash, TimeZone, AuthProvider, CreatedAt
- `SmokingEvent`
  - Id, UserId, EventAt, CigaretteCount, ContextNote, CreatedAt
- `DailySmokingStat`
  - Id, UserId, Date, TotalCigarettes, EventCount
- `CollectionWindow`
  - Id, UserId, StartDate, EndDate, Status
- `QuitPlan`
  - Id, UserId, CollectionWindowId, QuitStartDate, QuitEndDate, Version, PlanJson, Status
- `QuitPlanTask`
  - Id, QuitPlanId, Date, TaskType, Description, IsCompleted, CompletedAt
- `RelapseEvent`
  - Id, UserId, OccurredAt, Severity, Note
- `PlanAdjustment`
  - Id, QuitPlanId, TriggerType, Reason, NewPlanVersion, CreatedAt
- `NotificationSchedule`
  - Id, UserId, Type, ScheduledAt, SentAt, Status
- `AuditLog`
  - Id, UserId, ActionType, MetadataJson, CreatedAt

## 5) API Surface (Initial)

### Auth

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `GET /api/auth/google/start` (optional)
- `GET /api/auth/google/callback` (optional)

### Habit Tracking

- `POST /api/smoking-events`
- `GET /api/smoking-events?from=&to=`
- `GET /api/stats/daily?from=&to=`

### Range Selection

- `POST /api/collection-windows`
- `GET /api/collection-windows/current`

### AI Planning

- `POST /api/quit-plans/generate`
- `GET /api/quit-plans/current`
- `POST /api/quit-plans/{id}/adjust`

### Adherence

- `POST /api/quit-plan-tasks/{id}/complete`
- `POST /api/relapses`
- `GET /api/adherence/summary?from=&to=`

## 6) AI Integration Design

- Implement `IQuitPlanGenerator` interface in Application layer.
- Infrastructure adapter calls provider (OpenAI/Azure OpenAI/etc.).
- Prompt template inputs:
  - Collection statistics
  - Smoking time/frequency profile
  - User-selected quit timeframe
  - Constraints/preferences
- Enforce structured JSON output contract.
- Validate schema before persistence.
- Add moderation/safety filters and fallback behavior.

Fallback strategy when AI fails:

1. Retry with exponential backoff.
2. Return deterministic baseline plan template.
3. Log incident with correlation ID.

## 7) Security Architecture

- JWT bearer authentication for API access.
- Refresh token rotation + revocation list.
- Role-based authorization for admin endpoints.
- HTTPS everywhere; secure secrets via environment variables.
- Hash passwords with `ASP.NET Core Identity` defaults or Argon2-compatible provider.
- CSRF not required for pure bearer APIs but guard external auth callbacks.

## 8) DevOps and Environments

### Docker Compose Services (minimum)

- `webapi` (.NET 10 API)
- `frontend` (Blazor WASM static host / reverse proxy)
- `postgres`
- `pgadmin` (optional non-prod)

### Environment Strategy

- `dev`, `staging`, `prod` config isolation.
- Migration execution on startup only in non-prod (or dedicated migration job).
- Structured logging and distributed correlation IDs.

### Observability

- Metrics: request latency, error rate, AI failure rate, plan generation duration.
- Logs: JSON structured logs with user-safe metadata.
- Traces: OpenTelemetry instrumentation recommended.

## 9) Scalability and Mobile Readiness

- Keep API versioned (`/api/v1`).
- Frontend-independent DTO contracts.
- Idempotent write endpoints where practical.
- Use UTC in storage, user timezone in presentation.
- Avoid Blazor-specific coupling in backend.

## 10) Testing Strategy

- Unit tests: domain rules, plan validation, date-window logic.
- Integration tests: API + PostgreSQL (test container).
- Contract tests: AI response schema conformance.
- End-to-end smoke test: onboarding → tracking → plan generation → adherence update.

## 11) Implementation Sequence (Suggested)

1. Auth + user profile
2. Smoking event logging + basic stats
3. Collection/quit range selection
4. AI plan generation (v1)
5. Plan task execution + relapse logging
6. Adaptive plan adjustment
7. Notifications and admin tooling
