# AI Helpdesk: current operation

## Purpose and architecture

Local prototype for fictional IT reports. Angular 21, Material, Tailwind and existing NgRx actions/effects/reducer provide the UI. One .NET 10 API uses EF Core and SQLite, Cloudflare Workers AI for optional external analysis, a local deterministic fallback, a simulated TOPdesk REST adapter and optional MailKit/Mailpit notifications. No RAG, embeddings or autonomous AI agent is used.

## Start and configuration

Run `dotnet run --no-launch-profile --urls http://127.0.0.1:5099` from `backend/Eatrend.Helpdesk.Api`. Run `npm.cmd start -- --host 127.0.0.1 --port 4200` from `frontend`. Open http://127.0.0.1:4200/.

Follow the [Windows setup guide](CLOUDFLARE.md) for credentials. Set the model with `Cloudflare:Model` and the timeout with `PlanningAI:TimeoutSeconds` (1–300 seconds). Restart the API after changing settings.

`ConnectionStrings__Helpdesk` selects the SQLite file. Default: `helpdesk-demo.db` in the API working directory. `Topdesk__BaseUrl` defaults to http://127.0.0.1:5099/. Set `PlanningAI__Provider=Mock` for an explicitly offline demonstration.

## Submission and automatic creation

1. The form validates name, email, site, title and description, displays progress and blocks repeated clicks.
2. The API validates required fields and length limits. It checks an idempotency key and a normalized report hash using persistent unique indexes. Exact duplicates return the original record without another analysis or external creation.
3. The local report is persisted as `Processing` before analysis. Original text and reporter contact details remain in local SQLite.
4. Recognized prompt injection or credentials skip external AI. A separate local rule handles recognized physical incidents. For other reports, Cloudflare Workers AI receives the masked issue and examples as structured user data, separate from the backend instructions.
5. The adapter requests JSON and caps output at 1600 completion tokens. The default Qwen model receives a JSON schema and a request to disable thinking. Other models receive the JSON instructions in the prompt.
6. The backend checks the exact eight assessment fields, JSON types, enum values, nonempty strings and length limits. Truncated or invalid output is rejected. JSON inside a complete Markdown fence is accepted.
7. Normal assessments automatically call the simulated TOPdesk API and finish as `Created`, with an external ID visible in the submission dialog. No additional confirmation is required for these cases.
8. Anomalies pause automatic creation: model-requested review, category Other or recognized credentials. The dialog retains summary, category, priority, solution and reason. Approve or reject directly there, or on the details page.
9. AI timeout, rate limit, authentication/provider errors or invalid output use local preliminary analysis and `NeedsHumanReview`. TOPdesk failure retains the AI result, no confirmed external ID, and a manual retry option.

## Anomalies and priority

Open **Priority matrix** from the ticket list to edit the nine impact and urgency combinations and the automatic-creation setting for physical incidents. The API validates the full matrix and stores it in SQLite. New submissions use one snapshot for both the Cloudflare prompt and the backend decision. The defaults are Low/Low/Medium for Individual, Medium/Medium/High for Department, and Medium/High/Critical for Organization, in order of increasing urgency.

Under **Classification examples**, add, edit or remove up to ten fictional scenarios. Set an impact and urgency for each, then save them with the matrix. Cloudflare sees these as illustrative data for new submissions. Cloudflare uses the matrix as a reference and supplies the selected priority and rationale. For local analysis, the matrix determines the priority and the physical-incident rule applies locally.

A validated Cloudflare decision supplies the stored priority. The rationale shows both the AI priority and matrix recommendation. A difference alone permits automatic creation and is logged with both values. Recognized physical injury, fire or physical damage takes Critical priority through a local phrase-based rule. By default this creates a simulated ticket automatically. Turning the setting off requires manual approval. Credential and prompt-injection safeguards still require review. The rule only recognizes supported phrases and simple qualifiers.

`analysisProvider=Cloudflare` means validated external analysis. `LocalFallback` means local preliminary analysis after failure. `Mock` means explicit local analysis. `PhysicalIncidentRule` identifies the local physical incident assessment.

## Manual decisions, failure and duplication

`POST /api/tickets/{id}/approve` creates the simulated external ticket only for a reviewable report. Success sets `Created`, clears review and stores the ID. Repeated approval after success is rejected. `POST /api/tickets/{id}/reject` sets `Rejected` without an external ticket. The dialog remains open to show either result; buttons are disabled while a mutation is running. On failure it preserves the assessment and permits retry.

The simulator returns a deterministic ID based on the local ticket ID, so retries refer to the same simulated external identity. It is not a real TOPdesk installation, and there is no production delivery guarantee or distributed concurrency protocol. Similar non-identical reports are not merged. Exact content deduplication has no time window.

## API and screens

`GET /api/health`: provider/configuration presence, not a live upstream availability probe. `GET /api/tickets`: paged list with search/priority filtering. `GET /api/tickets/{id}`: details. `POST /api/tickets`: submission. `POST /api/tickets/{id}/close`: close. `DELETE /api/tickets/{id}`: local deletion. `GET /api/mock-topdesk/tickets`: confirmed simulated external tickets. `GET /api/priority-matrix` reads the settings and `PUT /api/priority-matrix` saves them. No separate TOPdesk web application is installed.

## Security and logging

Recognized credentials prevent external analysis. Outbound data is still masked for recognized email, Hungarian phone and secret patterns. The API rejects Cloudflare assessments containing detected instructions, credentials or its exact configured token and uses local fallback. Detection is heuristic and can both miss unusual input and flag benign text. Use fictional data only. The model has no tools and backend rules control ticket creation.

Structured application logs include request correlation, provider/model, response duration, tokens when reported, HTTP status, failure type, timeout/fallback and ticket status across the relevant events. The adapter records the model ID. Raw prompts, response bodies, reporter email and API keys are not application log properties. Serilog writes to the console and repository-root `logs/helpdesk-YYYYMMDD.log`, rolling daily or at 10 MiB and retaining up to 14 files.

There is no login or authorization; bind to loopback. Local reports are not encrypted at rest. The demo does not implement production migrations, rate limiting, background jobs or multi-instance coordination. Client cancellation or a crash during processing can leave a Processing record requiring investigation.

## Email

See the [Windows setup guide](CLOUDFLARE.md#5-optional-local-email) to install and start Mailpit.

`appsettings.json` now configures Smtp Host=127.0.0.1, Port=1025, From=helpdesk@example.test and To=support@testtask.hu. The notifier sends only after a confirmed Created result with an external ID, through both automatic creation and manual approval. Rejection, pending review and duplicate submissions do not send a creation message.

The HTML and plain text template includes external ID, category, priority, analysis source, status and a local details link. It omits original issue text and reporter contact details. See `MailpitNotifier.BuildMessage`. SMTP operations are bounded to five seconds; failures are sanitized in logs and do not undo ticket creation. Notification status (`NotSent`, `Sent`, `Failed`, `Skipped`) and its timestamp are persisted in SQLite and shown in ticket details and the header bell. There is no durable mail retry queue.

Mailpit captures mail locally. It does NOT deliver to the real support@testtask.hu inbox. Real delivery requires an authorized SMTP account, TLS/authentication implementation and appropriate sender/domain verification; those are not configured in this prototype.

Verified: a fictional reviewable report sent no email before approval, approval created HD-DDBC5DB9 and exactly one message to support@testtask.hu in Mailpit, and repeating the submission did not send another message. Backend tests: 43/43 passed after notification changes.
## Verification and presentation

Backend: `dotnet test backend/Eatrend.Helpdesk.Tests/Eatrend.Helpdesk.Tests.csproj --no-restore`. Frontend: `npm.cmd test -- --watch=false` and `npm.cmd run build` in frontend. Automated AI tests use simulated HTTP responses.

On 2026-12-13, the backend built and passed 48 tests. The frontend passed 5 tests and produced a production build. Verification used .NET SDK 11.0.101 targeting .NET 10, Angular 21.2.27, Node 26.15.0 and npm 11.21.3. The backend health endpoint reported Cloudflare configured with fictional credentials. Live Workers AI authentication and inference await a test with an account token.

The priority matrix checkpoint used .NET SDK 10.0.405. The Release build and all 52 backend tests passed. The frontend production build and 6 tests passed. The editor test verified saving an edited cell and the approval toggle. A separate local API instance in Mock mode returned the default matrix, saved and returned edited settings, rejected an incomplete matrix with HTTP 400, and applied the settings to fictional reports. The test received a simulated external ticket ID for an automatically approved fire report and a review status for an injury report with automatic creation switched off. Live Cloudflare inference and browser network pacing were not exercised in this checkpoint.

The classification examples checkpoint passed 53 backend tests, 6 frontend tests and the Angular production build. The editor test added and saved a fictional scenario. Backend checks confirmed that examples are included in the Cloudflare request with a simulated HTTP handler, that custom examples replace the seeded examples in the prompt, and that matrix priority still comes from impact and urgency. No live Cloudflare request was made for this checkpoint.

A version mismatch check reproduced the old API response without an examples field. The editor now renders the nine cells in read-only mode with a restart and retry message for that response. The updated API returned five default examples and saved and reloaded a sixth in an isolated database. All 7 frontend tests and the production build passed.

The automatic AI priority checkpoint passed 55 backend tests, 7 frontend tests and the production build. With simulated Cloudflare and TOPdesk responses, an AI High decision against a Medium matrix recommendation created the ticket with High priority and recorded both values and the rationale. An explicit AI review flag still produced a pending ticket. Live Cloudflare inference was outside this checkpoint.

The injection-defense checkpoint passed 60 backend tests. Tests confirmed that reports with recognized instructions or fictional credentials stay local, examples remain outside the system message, and otherwise valid JSON is rejected when assessment text contains recognizable instructions or sensitive values. A source review found parameterized data access on the inspected report and matrix paths and text interpolation for ticket display. Model robustness against novel prompts and production access control remain outside these checks.

The routing checkpoint passed 8 frontend tests and the Angular production build. The build emitted separate lazy chunks for the ticket routes, overview, ticket details, priority matrix and report form. A router test opened the matrix without requesting ticket data, navigated to the overview, and opened the deferred form through the new-ticket button. The build reported an initial total of 338.42 kB uncompressed.

The logging and operations checkpoint passed 53 backend tests in Release. The API was started from its project folder with an isolated SQLite database in Mock mode. A fictional ticket remained Created with notification Failed before Mailpit started. After Mailpit v1.35.1 started, a second fictional ticket returned Created and Sent, and the message was confirmed in the Mailpit inbox. The repository-root log contained the ticket identifiers and notification outcomes. A check for the test email address and report body found neither in the log. File rotation and retention were configured and were not exercised in this smoke check.

Demonstrate a printer issue, a department outage, an anomaly requiring a manual decision, exact duplicate submission and an upstream failure. Free-model latency and availability vary. Browser click-through is not covered by the reducer unit tests.

## AI assistance

Codex assisted with implementation, debugging, tests and documentation. Generated suggestions require human review. Valid JSON does not establish factual accuracy or fluent Hungarian wording. The prototype is suitable for a local fictional-data demo, not production.
## In-app notifications
The ticket list loads when the overview opens. Submissions and ticket actions update the existing client state from their API responses. The header bell uses that list (up to 100 records), displays its newest 20, and marks loaded IDs as read in browser localStorage on opening. Old records start with NotSent because historical delivery cannot be inferred. Live persistence check returned Created / Sent with timestamp for HD-CE3EDA7E.
