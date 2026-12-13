# AI Helpdesk: current operation

## Purpose and architecture

Local prototype for fictional IT reports. Angular 21, Material, Tailwind and existing NgRx actions/effects/reducer provide the UI. One .NET 10 API uses EF Core and SQLite, OpenRouter for optional external analysis, a local deterministic fallback, a simulated TOPdesk REST adapter and optional MailKit/Mailpit notifications. No RAG, embeddings or autonomous AI agent is used.

## Start and configuration

Run `dotnet run --urls http://127.0.0.1:5099` from `backend/Eatrend.Helpdesk.Api`. Run `npm.cmd start -- --host 127.0.0.1 --port 4200` from `frontend`. Open http://127.0.0.1:4200/.

Edit `backend/Eatrend.Helpdesk.Api/appsettings.json`: `PlanningAI:Provider`, `PlanningAI:Model`, `PlanningAI:TimeoutSeconds`. The current model is `nvidia/nemotron-3.5-lightning:free`; timeout is 300 seconds, bounded to 1–300. Environment variables override JSON: remove `PlanningAI__Model` from the starting shell to use the file. Restart after configuration changes. Never put API keys in JSON or source. Use `PlanningAI__ApiKey`; the existing `LEXIMENTOR_AI_API_KEY` environment variable is also accepted as a fallback credential. User environment changes affect new processes; the running process retains its environment.

`ConnectionStrings__Helpdesk` selects the SQLite file. Default: `helpdesk-demo.db` in the API working directory. `Topdesk__BaseUrl` defaults to http://127.0.0.1:5099/. Set `PlanningAI__Provider=Mock` for an explicitly offline demonstration.

## Submission and automatic creation

1. The form validates name, email, site, title and description, displays progress and blocks repeated clicks.
2. The API validates required fields and length limits. It checks an idempotency key and a normalized report hash using persistent unique indexes. Exact duplicates return the original record without another analysis or external creation.
3. The local report is persisted as `Processing` before analysis. Original text and reporter contact details remain in local SQLite.
4. Recognized prompt injection skips external AI. Otherwise only masked title and description go to OpenRouter, never the separate name, email or site fields.
5. The adapter requests JSON. The NVIDIA model does not receive unsupported `response_format`; other currently supported integrations use JSON-object mode. `include_reasoning=false` suppresses returned reasoning. The output cap is 4000 tokens. Model capabilities vary: choosing any arbitrary model does not guarantee compatibility.
6. The backend checks the exact eight assessment fields, JSON types, enum values, nonempty strings and length limits. Truncated or invalid output is rejected. JSON inside a complete Markdown fence is accepted.
7. Normal assessments automatically call the simulated TOPdesk API and finish as `Created`, with an external ID visible in the submission dialog. No additional confirmation is required for these cases.
8. Anomalies pause automatic creation: model-requested review, category Other, priority disagreement or recognized credentials. The dialog retains summary, category, priority, solution and reason. Approve or reject directly there, or on the details page.
9. AI timeout, rate limit, authentication/provider errors or invalid output use local preliminary analysis and `NeedsHumanReview`. TOPdesk failure retains the AI result, no confirmed external ID, and a manual retry option.

## Anomalies and priority

The model receives the same matrix the backend uses. Individual: Low/Medium urgency gives Low priority; High gives Medium. Department: Low/Medium gives Medium; High gives High. Organization: Low gives Medium, Medium gives High, High gives Critical.

The AI priority is retained when it differs, with a warning and manual review. This is a business-rule disagreement, not necessarily an AI connection error. `analysisProvider=OpenRouter` means validated external analysis; `LocalFallback` means local preliminary analysis after failure; `Mock` means explicit local analysis. Review status alone does not establish a provider failure.

## Manual decisions, failure and duplication

`POST /api/tickets/{id}/approve` creates the simulated external ticket only for a reviewable report. Success sets `Created`, clears review and stores the ID. Repeated approval after success is rejected. `POST /api/tickets/{id}/reject` sets `Rejected` without an external ticket. The dialog remains open to show either result; buttons are disabled while a mutation is running. On failure it preserves the assessment and permits retry.

The simulator returns a deterministic ID based on the local ticket ID, so retries refer to the same simulated external identity. It is not a real TOPdesk installation, and there is no production delivery guarantee or distributed concurrency protocol. Similar non-identical reports are not merged. Exact content deduplication has no time window.

## API and screens

`GET /api/health`: provider/configuration presence, not a live upstream availability probe. `GET /api/tickets`: paged list with search/priority filtering. `GET /api/tickets/{id}`: details. `POST /api/tickets`: submission. `POST /api/tickets/{id}/close`: close. `DELETE /api/tickets/{id}`: local deletion. `GET /api/mock-topdesk/tickets`: confirmed simulated external tickets. No separate TOPdesk web application is installed.

## Security and logging

Known email, Hungarian phone, credential assignment, bearer token, API key and long-identifier patterns are masked before external analysis. Detection is heuristic and can miss unusual secrets or over-mask benign identifiers. Use fictional data only. AI output is untrusted; the model has no tools and cannot itself perform external actions. Backend business rules control creation.

Structured application logs include request correlation, provider/model, response duration, tokens when reported, HTTP status, failure type, timeout/fallback and ticket status across the relevant events. Some workflow messages identify the provider rather than the concrete model; the adapter records the model ID. Raw prompts, response bodies, reporter email and API keys are not application log properties.

There is no login or authorization; bind to loopback. Local reports are not encrypted at rest. The demo does not implement production migrations, rate limiting, background jobs or multi-instance coordination. Client cancellation or a crash during processing can leave a Processing record requiring investigation.

## Email

Mailpit v1.34.1 is installed locally in `%TEMP%/eatrend-mailpit/mailpit.exe`. It binds SMTP to 127.0.0.1:1025 and its inbox to http://127.0.0.1:8025/. Start again with `mailpit.exe --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025 --database D:/ms-crm/eatrend_beadando/mailpit-demo.db` from its install directory. No Docker service is required. The executable is a local demo tool, not a repository dependency.

`appsettings.json` now configures Smtp Host=127.0.0.1, Port=1025, From=helpdesk@example.test and To=support@testtask.hu. The notifier sends only after a confirmed Created result with an external ID, through both automatic creation and manual approval. Rejection, pending review and duplicate submissions do not send a creation message.

The HTML and plain text template includes external ID, category, priority, analysis source, status and a local details link. It omits original issue text and reporter contact details. See `MailpitNotifier.BuildMessage`. SMTP operations are bounded to five seconds; failures are sanitized in logs and do not undo ticket creation. Notification status (`NotSent`, `Sent`, `Failed`, `Skipped`) and its timestamp are persisted in SQLite and shown in ticket details and the header bell. There is no durable mail retry queue.

Mailpit captures mail locally. It does NOT deliver to the real support@testtask.hu inbox. Real delivery requires an authorized SMTP account, TLS/authentication implementation and appropriate sender/domain verification; those are not configured in this prototype.

Verified: a fictional reviewable report sent no email before approval, approval created HD-DDBC5DB9 and exactly one message to support@testtask.hu in Mailpit, and repeating the submission did not send another message. Backend tests: 43/43 passed after notification changes.
## Verification and presentation

Backend: `dotnet test backend/Eatrend.Helpdesk.Tests/Eatrend.Helpdesk.Tests.csproj --no-restore`. Frontend: `npm.cmd test -- --watch=false` and `npm.cmd run build` in frontend. Automated AI tests use simulated HTTP responses and do not depend on OpenRouter.

Demonstrate a printer issue, a department outage, an anomaly requiring a manual decision, exact duplicate submission and an upstream failure. Free-model latency and availability vary. A prior NVIDIA live probe returned Network/Department/High in 19.7 seconds; that is an observation, not a response-time guarantee. This change is additionally checked with an automatic-creation live probe; report the actual result separately. Browser click-through is not covered by the reducer unit tests.

## AI assistance

Codex assisted with implementation, debugging, tests and documentation. Generated suggestions require human review. Valid JSON does not establish factual accuracy or fluent Hungarian wording. The prototype is suitable for a local fictional-data demo, not production.
## Latest verification (2026-12-07)
Backend build through test: passed; xUnit 40/40. Frontend build passed; frontend tests 5/5. Live NVIDIA submission returned OpenRouter, Created, requiresHumanReview=false and external ID HD-C0660DC3 without an approval request. Repeating the exact request returned the same local ID. API and Angular dev server were left running. No browser automation or SMTP test was performed.

## In-app notifications
The header bell uses the existing ticket list (up to 100 records), displays the newest 20, and polls every 15 seconds. Opening marks the currently loaded IDs as read in browser localStorage. The unread count is browser-specific, not a server-side user inbox. Old records start with NotSent because historical delivery cannot be inferred. Live persistence check returned Created / Sent with timestamp for HD-CE3EDA7E.
