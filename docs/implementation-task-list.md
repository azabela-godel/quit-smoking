# Detailed Checkable Task List — Implementation Backlog

This checklist translates [User Stories Backlog](./user-stories.md) into implementation tasks.

## How to Use

- Mark each task as done only when objective evidence exists (code, tests, endpoint response, UI behavior).
- Keep task IDs in PR titles/descriptions (example: `US-E1 / T-E1-04`).
- Do not close a user story until all required tests are passing.

## Global Foundation Tasks (Cross-Story)

- [x] T-PLAT-01 Create `.sln` and projects under `src/backend` and `src/frontend`.
- [x] T-PLAT-02 Configure project references (`Api -> Application -> Domain`, `Infrastructure -> Application/Domain`, `Contracts` shared).
- [x] T-PLAT-03 Add PostgreSQL connection, EF Core provider, and initial DbContext registration.
- [x] T-PLAT-04 Add baseline middleware: exception handling, problem details, request logging, CORS.
- [x] T-PLAT-05 Add JWT authentication and authorization policies.
- [x] T-PLAT-06 Add API versioning (`/api/v1`) and OpenAPI/Swagger.
- [x] T-PLAT-07 Add Docker Compose services (`webapi`, `frontend`, `postgres`).
- [x] T-PLAT-08 Add test projects and test infrastructure (unit + integration test containers).
- [x] T-PLAT-09 Add CI workflow skeleton for build + tests.

---

## Epic A — Onboarding and Authentication

### US-A1 Register with Email/Password

- [x] T-A1-01 Create `User` entity + EF mapping (email unique index, timezone, auth provider).
- [x] T-A1-02 Implement `POST /api/v1/auth/register` command handler and endpoint.
- [x] T-A1-03 Add password policy validator (length/complexity).
- [x] T-A1-04 Add duplicate email check and user-friendly error response.
- [x] T-A1-05 Add Blazor registration page with client-side validation.
- [x] T-A1-06 Add unit tests for password and duplicate-email rules.
- [x] T-A1-07 Add integration test: successful register creates user profile row.

### US-A2 Login and Session Management

- [x] T-A2-01 Implement `POST /api/v1/auth/login` with credential verification.
- [x] T-A2-02 Implement access token + refresh token issuing.
- [x] T-A2-03 Implement `POST /api/v1/auth/refresh` with rotation and revocation checks.
- [x] T-A2-04 Persist refresh token metadata (hash, expiry, revoked flag).
- [x] T-A2-05 Add Blazor login flow and token storage strategy.
- [x] T-A2-06 Add auth guard for protected routes.
- [x] T-A2-07 Add integration tests for valid login, expired access token, invalid refresh token.

### US-A3 Login with Google (Optional)

- [ ] T-A3-01 Add Google OAuth/OIDC configuration settings and feature flag.
- [ ] T-A3-02 Implement `GET /api/v1/auth/google/start` and callback endpoint.
- [ ] T-A3-03 Add account link/create behavior for first-time Google sign-in.
- [ ] T-A3-04 Hide/show Google login button in Blazor based on feature flag.
- [ ] T-A3-05 Add integration test for callback flow when enabled.

---

## Epic B — Smoking History Collection

### US-B1 Log Smoking Event

- [x] T-B1-01 Create `SmokingEvent` entity + migration.
- [x] T-B1-02 Implement `POST /api/v1/smoking-events` with validation (`count > 0`).
- [x] T-B1-03 Default missing event time to current UTC with timezone-aware conversion.
- [x] T-B1-04 Add Blazor quick-log component (time + count).
- [x] T-B1-05 Add integration tests for create success and invalid count rejection.

### US-B2 View Daily and Period History

- [x] T-B2-01 Implement `GET /api/v1/smoking-events?from=&to=` with user ownership filtering.
- [x] T-B2-02 Implement `GET /api/v1/stats/daily?from=&to=` aggregation endpoint.
- [x] T-B2-03 Add date-range picker in Blazor history page.
- [x] T-B2-04 Build list + chart view from API responses.
- [x] T-B2-05 Ensure timezone conversion from UTC to profile timezone in UI.
- [x] T-B2-06 Add integration test verifying list totals match aggregate totals.

### US-B3 Edit/Delete Incorrect Events

- [x] T-B3-01 Implement `PUT /api/v1/smoking-events/{id}` with ownership checks.
- [x] T-B3-02 Implement `DELETE /api/v1/smoking-events/{id}` with ownership checks.
- [x] T-B3-03 Add confirmation dialog and edit form in Blazor.
- [x] T-B3-04 Trigger cache/state refresh after update/delete.
- [x] T-B3-05 Add integration tests for owner success and non-owner denial.

---

## Epic C — Time Range Configuration

### US-C1 Select Statistics Collection Window

- [x] T-C1-01 Create `CollectionWindow` entity + migration.
- [x] T-C1-02 Implement `POST /api/v1/collection-windows` with date-order validation.
- [x] T-C1-03 Implement `GET /api/v1/collection-windows/current` endpoint.
- [x] T-C1-04 Add Blazor UI for collection start/end date selection.
- [x] T-C1-05 Add integration tests for valid/invalid window creation.

### US-C2 Select Quit Plan Window

- [x] T-C2-01 Add quit window fields to plan request contract.
- [x] T-C2-02 Implement business validation (minimum plan length, allowed boundaries).
- [x] T-C2-03 Add quit-window selector in Blazor planning page.
- [x] T-C2-04 Display selected window in plan summary UI.
- [x] T-C2-05 Add unit tests for quit-window business rules.

---

## Epic D — Statistics and Insights

### US-D1 View Baseline Smoking Statistics

- [x] T-D1-01 Implement analytics service for avg cigarettes/day.
- [x] T-D1-02 Implement analytics service for frequency (events/day).
- [x] T-D1-03 Implement peak time-window calculation.
- [x] T-D1-04 Add dashboard widgets for baseline metrics.
- [x] T-D1-05 Add integration test for metrics correctness on seeded data.

### US-D2 Compare Progress Against Baseline

- [ ] T-D2-01 Implement comparison endpoint (`baseline` vs `current`).
- [ ] T-D2-02 Add reduction percentage calculations in backend response.
- [ ] T-D2-03 Add side-by-side comparison panel in Blazor dashboard.
- [ ] T-D2-04 Add unit tests for percentage math and rounding rules.

---

## Epic E — AI Quit Plan Generation

### US-E1 Generate Initial AI Quit Plan

- [x] T-E1-01 Create `QuitPlan` and `QuitPlanTask` entities + migration.
- [x] T-E1-02 Define `IQuitPlanGenerator` application interface.
- [x] T-E1-03 Implement infrastructure adapter to AI provider.
- [x] T-E1-04 Build prompt composer from stats + selected windows + user constraints.
- [x] T-E1-05 Enforce JSON schema validation for AI output.
- [x] T-E1-06 Implement `POST /api/v1/quit-plans/generate` endpoint and persistence.
- [x] T-E1-07 Add retry and fallback deterministic plan behavior.
- [x] T-E1-08 Add integration test covering generation + persistence version `1`.

### US-E2 Review and Accept Plan

- [x] T-E2-01 Implement `GET /api/v1/quit-plans/current` endpoint.
- [x] T-E2-02 Implement `POST /api/v1/quit-plans/{id}/accept` endpoint.
- [x] T-E2-03 Add plan viewer page (stages/tasks summary).
- [x] T-E2-04 Add Accept Plan action and active-plan status display.
- [x] T-E2-05 Add integration tests for accept flow and status transition.

### US-E3 Regenerate Plan After Relapse/Low Adherence

- [ ] T-E3-01 Implement replan trigger rules (relapse count, low adherence threshold).
- [ ] T-E3-02 Implement `POST /api/v1/quit-plans/{id}/adjust` endpoint.
- [ ] T-E3-03 Persist `PlanAdjustment` records and increment version.
- [ ] T-E3-04 Add UI to show “what changed” across versions.
- [ ] T-E3-05 Add integration tests ensuring prior versions stay immutable.

---

## Epic F — Plan Execution and Adherence

### US-F1 Complete Daily Plan Tasks

- [x] T-F1-01 Implement `POST /api/v1/quit-plan-tasks/{id}/complete` endpoint.
- [x] T-F1-02 Enforce task ownership and date constraints.
- [x] T-F1-03 Implement adherence metrics updater.
- [x] T-F1-04 Add task checklist UI by date.
- [x] T-F1-05 Add integration tests for completion and authorization boundaries.

### US-F2 Log Relapse Event

- [x] T-F2-01 Create `RelapseEvent` entity + migration.
- [x] T-F2-02 Implement `POST /api/v1/relapses` endpoint.
- [x] T-F2-03 Ensure relapse logging does not reset progress records.
- [x] T-F2-04 Add relapse form + immediate guidance panel in Blazor.
- [x] T-F2-05 Add integration tests for relapse creation and preserved history.

### US-F3 View Adherence Summary

- [ ] T-F3-01 Implement `GET /api/v1/adherence/summary?from=&to=` endpoint.
- [ ] T-F3-02 Add streak and completion-rate calculations.
- [ ] T-F3-03 Add period selector and summary cards in Blazor.
- [ ] T-F3-04 Add unit tests for streak logic edge cases.

---

## Epic G — Notifications and Engagement

### US-G1 Receive Risk-Time Reminders

- [ ] T-G1-01 Create `NotificationSchedule` entity + migration.
- [ ] T-G1-02 Build risk-window scheduler from analytics outputs.
- [ ] T-G1-03 Implement notification preference storage per user.
- [ ] T-G1-04 Integrate email/in-app notifier abstraction.
- [ ] T-G1-05 Add opt-in/opt-out settings page in Blazor.
- [ ] T-G1-06 Add integration tests for schedule creation and preference filtering.

### US-G2 Receive Missed-Log Prompts

- [ ] T-G2-01 Implement missed-log detector job with configurable threshold.
- [ ] T-G2-02 Ensure one prompt per threshold window (dedup logic).
- [ ] T-G2-03 Add configuration settings and admin override.
- [ ] T-G2-04 Add test coverage for dedup and threshold timing.

---

## Epic H — Admin, Privacy, and Operations

### US-H1 Access My Data Export

- [ ] T-H1-01 Implement export endpoint/job for user data bundle.
- [ ] T-H1-02 Include smoking events, stats, plans, adherence in export payload.
- [ ] T-H1-03 Add export request UI and download status.
- [ ] T-H1-04 Add integration test for export completeness.

### US-H2 Delete My Account and Data

- [ ] T-H2-01 Implement account deletion endpoint with confirmation token.
- [ ] T-H2-02 Implement data deletion workflow per retention policy.
- [ ] T-H2-03 Add account deletion UX with explicit irreversible warning.
- [ ] T-H2-04 Add integration test validating personal data removal.

### US-H3 Admin View of System Health (Internal)

- [ ] T-H3-01 Implement admin-only health aggregation endpoint.
- [ ] T-H3-02 Include API, database, and AI provider status indicators.
- [ ] T-H3-03 Add role-based authorization policy for admin endpoints.
- [ ] T-H3-04 Add admin dashboard view for service health.
- [ ] T-H3-05 Add integration tests for role access and status response.

---

## Release Checklists (Execution Order)

## MVP (Suggested)

- [ ] R-MVP-01 Complete stories: US-A1, US-A2, US-B1.
- [ ] R-MVP-02 Complete stories: US-B2, US-C1, US-C2, US-D1.
- [ ] R-MVP-03 Complete stories: US-E1, US-E2, US-F1.
- [ ] R-MVP-04 Complete stories: US-F2, US-D2, US-G2.
- [ ] R-MVP-05 Run full unit + integration test suite in CI.
- [ ] R-MVP-06 Demo end-to-end flow: register → log events → generate plan → complete tasks.

## Post-MVP

- [ ] R-P1-01 Complete optional auth story US-A3.
- [ ] R-P1-02 Complete adaptive planning story US-E3.
- [ ] R-P1-03 Complete risk-time reminders story US-G1.
- [ ] R-P1-04 Complete privacy/admin epic H (US-H1, US-H2, US-H3).

---

## Definition of Done (Per User Story)

- [ ] DOD-01 Required backend endpoints implemented and documented in OpenAPI.
- [ ] DOD-02 Required DB migrations created and applied locally.
- [ ] DOD-03 Required frontend screens/components implemented.
- [ ] DOD-04 Unit and integration tests pass for story scope.
- [ ] DOD-05 Authorization and ownership checks validated.
- [ ] DOD-06 Logging/error handling implemented for failure paths.
- [ ] DOD-07 Story acceptance criteria from `docs/user-stories.md` verified.
