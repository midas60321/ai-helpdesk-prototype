# AI Helpdesk Prototype

Angular 21 + .NET 10 local helpdesk demo with EF Core/SQLite, Cloudflare Workers AI, deterministic fallback, simulated TOPdesk REST integration and MailKit/Mailpit notifications. Use fictional data only. No user authentication is implemented; run on loopback.

## Setup

Install .NET 10 SDK and Node.js 24. Run `dotnet restore` in `backend/Eatrend.Helpdesk.Api` and `npm.cmd ci` in `frontend`.

Copy `backend/Eatrend.Helpdesk.Api/cloudflare.Local.example.json` to `cloudflare.Local.json` in the same folder and fill in your Workers AI token and account ID. The local file is ignored by Git. Environment variables `Cloudflare__ApiKey`, `Cloudflare__AccountId`, `Cloudflare__Model` override it. Never put secrets in frontend files or committed configuration.

Current provider: `PlanningAI:Provider=Cloudflare`; model: `@cf/qwen/qwen3.8-27b`; timeout: `PlanningAI:TimeoutSeconds=300`. Select `Mock` for offline operation, or `OpenRouter` with separate `PlanningAI__ApiKey` and `PlanningAI__Model` configuration. Model capabilities and account quotas vary.

API (from its folder): `dotnet run --no-launch-profile --urls http://127.0.0.1:5099`.
UI (from frontend): `npm.cmd start -- --host 127.0.0.1 --port 4200`.
Open http://127.0.0.1:4200/. Health: http://127.0.0.1:5099/api/health (configuration presence only).

Mailpit is a separate local tool: `mailpit --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025`. View captured messages at http://127.0.0.1:8025/. The configured support@testtask.hu recipient is captured locally, not delivered to that real inbox.

## Structure and behavior

- `frontend/src/app/features/report-issue/`: components, typed models/services and existing NgRx actions/effects/reducer under `+state/`.
- `backend/Eatrend.Helpdesk.Api/Controllers/`: REST endpoints; `Services/AI`, `Security`, `Tickets`, `Notifications`: focused responsibilities; `Data/` and `Models/`: persistence.
- Normal validated analysis automatically creates a simulated ticket. Anomalies and AI failures require review; approval/rejection and retry happen in the submission dialog. Confirmed creation closes it.
- Exact duplicates reuse a persistent idempotency key/content hash. Notification outcome is persisted, with a browser-local unread bell.
- AI input is masked and output validated. The model cannot invoke tools. Pattern-based privacy/injection controls are incomplete; original reports remain locally stored.

## Verification

From repository root: `dotnet test backend/Eatrend.Helpdesk.Tests/Eatrend.Helpdesk.Tests.csproj`.
From frontend: `npm.cmd test -- --watch=false` and `npm.cmd run build`.
Latest verification: backend 50/50, frontend 5/5, builds passed. AI tests use fake HTTP handlers. Cloudflare live connectivity requires a valid token/account; test success alone does not establish live availability.

Hungarian handout: [BEADANDO.md](docs/BEADANDO.md), [three-page PDF](docs/Helpdesk-Specification.pdf), [Cloudflare setup, secret transfer and current limitations](docs/CLOUDFLARE.md). No login/authorization, real TOPdesk, remote mail delivery or durable retry queue is implemented.
