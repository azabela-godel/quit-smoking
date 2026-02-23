# User Stories Backlog — AI-Assisted Quit Smoking Application

## Story Format

- **ID**: Unique identifier
- **As a**: User role
- **I want**: Capability
- **So that**: Value
- **Acceptance Criteria**: Testable conditions

## Epic A — Onboarding and Authentication

### US-A1: Register with Email/Password

- **As a** new user
- **I want** to create an account using email and password
- **So that** I can securely access my quit journey

**Acceptance Criteria**

- User can register with valid email and password.
- Password policy is enforced.
- Duplicate email is rejected with clear message.
- Successful registration creates a user profile.

### US-A2: Login and Session Management

- **As a** returning user
- **I want** to log in and stay authenticated
- **So that** I can continue tracking and planning

**Acceptance Criteria**

- Valid credentials issue access + refresh tokens.
- Expired access token can be refreshed.
- Revoked/invalid refresh token is rejected.

### US-A3: Login with Google (Optional)

- **As a** user
- **I want** to sign in with Google
- **So that** I can onboard faster

**Acceptance Criteria**

- Google login can be initiated from login page.
- Successful callback links or creates local user record.
- If Google auth disabled, UI option is hidden.

## Epic B — Smoking History Collection

### US-B1: Log Smoking Event

- **As a** user
- **I want** to quickly log each smoking event with time and amount
- **So that** my habit data is accurate

**Acceptance Criteria**

- User can create event with timestamp and cigarette count.
- Event defaults to current time but supports edits.
- Validation blocks negative/zero quantities.

### US-B2: View Daily and Period History

- **As a** user
- **I want** to view my smoking logs for selected dates
- **So that** I can understand behavior trends

**Acceptance Criteria**

- User can filter by date range.
- List and chart views show matching totals.
- Timezone handling is consistent with profile.

### US-B3: Edit/Delete Incorrect Events

- **As a** user
- **I want** to correct mistakes in logged events
- **So that** analytics remain trustworthy

**Acceptance Criteria**

- User can edit timestamp and count for own events.
- User can delete own events with confirmation.
- Updated stats reflect changes immediately.

## Epic C — Time Range Configuration

### US-C1: Select Statistics Collection Window

- **As a** user
- **I want** to define the start and end date of data collection
- **So that** baseline statistics match my intended period

**Acceptance Criteria**

- User can set valid start and end dates.
- End date cannot be before start date.
- Active collection window is stored and retrievable.

### US-C2: Select Quit Plan Window

- **As a** user
- **I want** to define the start and end date for quitting
- **So that** the plan fits my schedule

**Acceptance Criteria**

- User can set quit period independent of collection period rules.
- Validation enforces business constraints (e.g., minimum length).
- Selected quit window is visible in plan summary.

## Epic D — Statistics and Insights

### US-D1: View Baseline Smoking Statistics

- **As a** user
- **I want** to see cigarettes/day, frequency, and time-of-day patterns
- **So that** I know when I am most at risk

**Acceptance Criteria**

- Dashboard shows average cigarettes/day for selected period.
- Frequency (events/day) is displayed.
- Peak smoking time windows are highlighted.

### US-D2: Compare Progress Against Baseline

- **As a** user
- **I want** to compare current behavior to baseline
- **So that** I can measure improvement

**Acceptance Criteria**

- Baseline and current period metrics are shown side-by-side.
- Reduction percentages are calculated correctly.

## Epic E — AI Quit Plan Generation

### US-E1: Generate Initial AI Quit Plan

- **As a** user
- **I want** an AI-generated plan based on my data and quit window
- **So that** I can follow a personalized path to quit

**Acceptance Criteria**

- Plan generation uses selected collection and quit windows.
- Plan contains daily or stage-based actionable tasks.
- Plan is persisted with version number.

### US-E2: Review and Accept Plan

- **As a** user
- **I want** to review the AI plan before starting
- **So that** I can commit to a clear strategy

**Acceptance Criteria**

- User can view full plan details in UI.
- User can accept plan and mark start.
- Accepted plan is marked active.

### US-E3: Regenerate Plan After Relapse/Low Adherence

- **As a** user
- **I want** the plan to adjust when I struggle
- **So that** recovery remains realistic and supportive

**Acceptance Criteria**

- Relapse or adherence trigger can request new plan version.
- Prior plan versions remain accessible for audit/history.
- New plan clearly indicates what changed.

## Epic F — Plan Execution and Adherence

### US-F1: Complete Daily Plan Tasks

- **As a** user
- **I want** to mark tasks as completed
- **So that** I can track adherence

**Acceptance Criteria**

- Daily tasks are listed by date.
- Task completion updates adherence metrics.
- Users cannot complete tasks for other users.

### US-F2: Log Relapse Event

- **As a** user
- **I want** to log a relapse without stigma
- **So that** the app can help me recover quickly

**Acceptance Criteria**

- User can record relapse time and optional note.
- Logging relapse does not erase progress history.
- User receives next-step guidance after logging relapse.

### US-F3: View Adherence Summary

- **As a** user
- **I want** weekly adherence summaries
- **So that** I stay motivated

**Acceptance Criteria**

- Summary includes completion rate and streaks.
- Summary period can be changed.

## Epic G — Notifications and Engagement

### US-G1: Receive Risk-Time Reminders

- **As a** user
- **I want** reminders near my high-risk smoking times
- **So that** I can apply coping actions proactively

**Acceptance Criteria**

- Reminder schedule aligns with identified risk windows.
- User can opt in/out of reminder types.

### US-G2: Receive Missed-Log Prompts

- **As a** user
- **I want** prompts when I stop logging for too long
- **So that** my data quality stays high

**Acceptance Criteria**

- Missed-log threshold is configurable.
- Prompt is sent once per threshold period.

## Epic H — Admin, Privacy, and Operations

### US-H1: Access My Data Export

- **As a** user
- **I want** to export my history and plans
- **So that** I can keep personal records

**Acceptance Criteria**

- User can request data export.
- Export includes smoking events, stats, plans, and adherence.

### US-H2: Delete My Account and Data

- **As a** user
- **I want** to delete my account
- **So that** I control my data lifecycle

**Acceptance Criteria**

- User can initiate account deletion with confirmation.
- Data deletion follows defined retention policy.

### US-H3: Admin View of System Health (Internal)

- **As an** admin
- **I want** high-level operational status
- **So that** I can detect service issues early

**Acceptance Criteria**

- Admin can see API, DB, and AI integration health indicators.
- Access is restricted to admin role.

## Suggested Prioritization (MVP)

- Sprint 1: US-A1, US-A2, US-B1
- Sprint 2: US-B2, US-C1, US-C2, US-D1
- Sprint 3: US-E1, US-E2, US-F1
- Sprint 4: US-F2, US-D2, US-G2
- Optional after MVP: US-A3, US-E3, US-G1, Epic H
