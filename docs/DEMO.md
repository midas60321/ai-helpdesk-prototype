# Helpdesk demo: current implementation

## Run

Start the API from `backend/Eatrend.Helpdesk.Api` with `dotnet run --urls http://127.0.0.1:5099`. Start Angular from `frontend` with `npm.cmd start -- --host 127.0.0.1 --port 4200`. Open `http://127.0.0.1:4200/`. Use fictional data only. SQLite creates `helpdesk.db` locally; the file is ignored by Git.

## Flow

The form checks all five required fields, an e-mail pattern, whitespace-only input and maximum lengths. The API validates again. The ticket is inserted as `Processing` before analysis. The default mock analyzer returns the same JSON fields as the planned OpenAI provider. The backend assigns a priority from business impact and urgency, calls its simulated TOPdesk REST endpoint and stores the returned ticket ID. Completed and review-required tickets appear in the list. The frontend shows the analysis, priority and human-review flag. A Material snack bar confirms submission or reports a failure.

The database has unique indexes on the idempotency key and a SHA-256 hash of normalized e-mail, site, title and description. Repeating the same request returns the existing ticket; a simultaneous duplicate is caught by the database constraint. Similar but non-identical incidents require human review rather than automatic merging.

## Optional integrations

Set `AI__Provider=OpenAI`, `OpenAI__ApiKey` and `OpenAI__Model` to use the OpenAI adapter. The provider sends only redacted title and description; it does not send the reporter's name, e-mail or site. Its JSON response must contain the agreed fields, valid enum values and bounded text. A failure moves the ticket to `NeedsHumanReview`. The model name and API access must be supplied by the presenter; availability of a free OpenAI model is not assumed.

Set `Smtp__Host=127.0.0.1`, `Smtp__Port=1025` and `Smtp__From=helpdesk@example.test` to deliver a demo notification to Mailpit. Without these settings, e-mail is skipped. Mailpit itself is not bundled. SMTP delivery failures are logged against the ticket ID without logging the address or message body.

## Security and limits

- Prompt injection is treated as untrusted issue text on the server. A system instruction asks the AI to ignore issue-embedded commands, and its JSON is validated before use. The mock provider never sees or returns API keys.
- The external AI redactor masks common e-mail addresses and key/token/password assignments. This is a conservative filter, not a guarantee against every possible secret format. Use fictional reports for the demo and block sensitive real reports before enabling external AI.
- API secrets belong in environment variables or local user secrets. Do not put them in Angular, source files or logs. The demo has no login; bind it to loopback only. Production access requires authentication, authorization, HTTPS and rate limiting.
- `EnsureCreated()` keeps the demo simple but does not support migrations. The current content hash treats an identical report as a duplicate indefinitely. A production design would use a time window and a manual merge workflow.
- The simulated TOPdesk endpoint returns a deterministic ID. The demo does not represent live TOPdesk credentials or delivery guarantees. SMTP delivery outcome is logged but not persisted.
- MailKit is pinned to 4.16.0 and the transitive cryptography package is pinned to 10.0.13 after NuGet flagged older versions. Run a fresh package audit before any deployment.

## Evidence recorded

- `dotnet build`: passed after the mock TOPdesk addition and package updates with zero warnings.
- `npm.cmd run build`: passed after Signal Forms, Effects and Tailwind wiring.
- API smoke: POST returned 201 with structured assessment and a simulated TOPdesk ID; repeating the same idempotency key returned 200 with the same ticket ID; `/api/health` returned 200; `GET /api/tickets?pageSize=100` returned 200 and the saved list.
- xUnit: 8 tests passed, including the four required classification examples, prompt injection, invalid AI JSON and missing AI fields. Timeout and SMTP delivery still require focused tests.

## AI tool use

Codex assisted with the scaffold, UI, backend flow and documentation. The presenter should review the generated code and be able to explain each decision and limitation.
