# GitHub Copilot Instructions — Quit Smoking AI Platform

## 🚀 Project Goal (What this repo is for)
This repository implements an AI-assisted quit-smoking platform with:
- **Backend**: ASP.NET Core 9 Web API (Clean Architecture) providing authentication, data persistence, and AI plan generation.
- **Frontend**: Blazor WebAssembly SPA (C# + Razor) for tracking smoking events, viewing plans/statistics, and managing user progress.
- **AI Integration**: Provider-agnostic LLM adapter for generating quit plans, with deterministic fallback logic.
- **Containerized**: Docker Compose orchestration (backend, frontend, PostgreSQL) for local dev and deployment.

## 🧭 What to prioritize (Guidance for Copilot suggestions)
- **Follow existing architecture**: Keep clean separation between `Domain`, `Application`, `Infrastructure`, and `API` layers. Prefer adding features in the appropriate layer rather than coupling everything into controllers.
- **Maintain test coverage**: New behavior should include unit tests (xUnit) or integration tests (WebApplicationFactory). The project currently has strong test coverage; suggested changes should not reduce it.
- **C# style**: Use modern C# idioms (nullable reference types, `record` types for DTOs, `async/await`, `using` declarations) and follow existing naming conventions.
- **Minimal, incremental changes**: Prefer small PR-sized suggestions, aiming for high reviewability.

## ✅ Key workflows (How to run & validate changes)
### Run locally with Docker (recommended)
```powershell
cp .env.example .env
# Edit .env with JWT_SECRET and POSTGRES_PASSWORD
docker-compose up -d
```
- Frontend: http://localhost:8081
- Backend API: http://localhost:8080

### Run tests
```powershell
cd src
dotnet test
```

## 🔍 Important code locations (Where to look first)
- `src/backend/QuitSmoking.Api/Controllers/` – Web API endpoints
- `src/backend/QuitSmoking.Application/` – Application services, use cases, and business logic
- `src/backend/QuitSmoking.Domain/` – Domain models and business rules
- `src/backend/QuitSmoking.Infrastructure/` – Persistence, EF Core, DI registration, AI adapter
- `src/frontend/QuitSmoking.Web/` – Blazor UI, services, pages, and components

## 🧩 Suggested best practices
- **Use `CancellationToken`** in async APIs and service methods where appropriate (especially on controllers and long-running operations).
- **Avoid business logic in controllers**; keep controllers thin and delegate to application services.
- **Use DTOs for API boundaries**; avoid exposing domain entities directly.
- **Log relevant info** (using built-in logging abstractions) without leaking sensitive data.
- **Keep secrets out of source control**; `.env` is used for local config.

## 📌 When writing or suggesting code changes
- Ensure changes compile and tests still pass.
- When adding endpoints, update `QuitSmoking.Api.http` (API client collection) if applicable.
- Keep UI changes consistent with existing styling and component patterns.
- Document major behavior changes in `docs/` if they affect deployment or usage.

---

> ✨ Tip: If a change touches both backend and frontend, keep changes in separate commits (backend first, then frontend) and include small focused unit/integration tests for each layer.
