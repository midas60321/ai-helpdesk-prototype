# Eatrend IT Helpdesk prototype plan

## Final technology stack

| Area | Technology |
| --- | --- |
| Frontend | Angular 21+ |
| Design | Angular Material + Tailwind CSS |
| State management | NgRx SignalStore |
| Forms | Angular Signal Forms |
| Backend | .NET 10 Web API |
| Database | SQLite + Entity Framework Core |
| AI | Cloudflare Workers AI adapter + deterministic Mock AI provider |
| TOPdesk | Simulated REST API adapter |
| E-mail | MailKit + Mailpit |
| Logging | Serilog console and rolling repository-root file sinks through `ILogger<T>` |
| Testing | xUnit |
| Documentation | Markdown |

The demo defaults to Cloudflare Workers AI and the simulated TOPdesk adapter. Select Mock to run with fictional data without external credentials. Cloudflare Workers AI and MailKit/Mailpit are integration adapters behind typed application contracts. Secrets remain server-side and are supplied through environment variables or a Git-ignored local configuration file.

## Goal and demo scope

Build a small, explainable helpdesk flow with one Angular app and one ASP.NET Core API. A user submits a fictional issue; the API validates it, produces a structured AI recommendation, creates a simulated TOPdesk ticket through a REST adapter, and records a notification outcome. The demo must show a ticket ID or an understandable failure status. No real TOPdesk account or external AI service is required for the baseline demo.

## Committed deliverables

1. Accessible responsive report form: name, email, site, title, description, required-field feedback, submission state and confirmation.
2. API validation and a typed analysis contract containing category, priority, summary and suggested resolution. Start with a deterministic local analyzer so the demo works offline; an LLM adapter is optional and must validate its JSON output and fall back safely.
3. Simulated TOPdesk REST endpoint/client, idempotency key and persisted ticket/result state. Return the original result for a repeated submission. Handle timeouts, invalid responses and ambiguous outcomes explicitly.
4. Notification adapter with a local/demo delivery record. Display its status; real email is optional.
5. Security controls: strict server-side validation, bounded input, no secrets in source or logs, minimal data sent to any external AI, safe treatment of issue text as untrusted data, API access control suitable for a local demo, and structured sanitized logs.
6. Automated tests for the mandatory cases, a short architecture/run/limits document, security self-assessment, test evidence and AI-use disclosure.

## Milestones

1. Project skeleton, contracts and plan.
2. Form and API flow with deterministic analysis.
3. Ticket adapter, idempotency, notification and failure states.
4. Security review, required tests, documentation and demo rehearsal.

At each milestone, run relevant checks and record expected versus observed results. Commit meaningful working checkpoints when a Git repository is available. Do not claim a test passed without execution evidence.

## Design choices

- Use one Angular app and one ASP.NET Core process. Prefer the shortest correct path through normal application entry points.
- Keep application types explicit in C# and TypeScript. Use typed request/response objects instead of long parameter lists.
- Keep each Angular component in its own folder. Keep backend domain, application and infrastructure responsibilities separate, but add an interface only when an actual alternative implementation exists.
- Use SQLite only when persistent deduplication and outcome history are implemented. Keep one API instance for the demo.
- Priority should reflect both business impact and urgency. Expected fixed examples: printer issue = Low; finance department network outage = High; phishing email = IT Security; forgotten password = Access Management.
- The default matrix is editable from the overview and stored in SQLite. A local rule assigns Critical priority to recognized physical incidents, with automatic simulated ticket creation enabled by default.
- The matrix editor saves classification examples and reference priorities for Cloudflare. The validated Cloudflare decision is applied automatically unless an independent review condition applies. The saved matrix determines local-analysis priority.

## Out of scope for the baseline

Production SSO, live TOPdesk credentials, real email delivery, multi-instance coordination, and a production-grade LLM integration. Mark any implemented optional feature and its limits clearly.
