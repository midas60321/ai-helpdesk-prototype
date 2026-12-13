# IT helpdesk prototype | Customer specification

## 1. Purpose and delivery scope

The prototype demonstrates how an internal IT report becomes a classified, prioritized and traceable helpdesk ticket. It supports self-service reporting, AI-assisted classification, human review of exceptions, simulated TOPdesk creation and local email notification. The demo runs on one Windows workstation with fictional records.

The interface supports two usage patterns. A reporter enters a problem and sees the result. A reviewer opens the same interface to inspect the assessment, resolve pending decisions and maintain the priority matrix. These are functional roles for the demo. The current build has no account sign-in or role enforcement.

## 2. System components

| Component | Responsibility | Default location |
| --- | --- | --- |
| Angular web application | Report form, ticket overview and details, review actions, priority matrix and notification bell | `127.0.0.1:4200` |
| ASP.NET Core API | Input validation, duplicate detection, AI coordination, priority policy, review and ticket lifecycle | `127.0.0.1:5099` |
| Cloudflare Workers AI | Optional external classification through the backend. The checked-in configuration selects Cloudflare. | External HTTPS API |
| Local Mock analyzer | Deterministic keyword-based classification for an offline demo and local fallback | Inside the backend |
| TOPdesk simulator | REST-compatible demonstration of external ticket creation and a list of confirmed simulated tickets | Inside the same backend process |
| SQLite | Local persistent record and settings storage through EF Core | `backend/Eatrend.Helpdesk.Api/helpdesk-demo.db` with the documented launch |
| Mailpit | Local SMTP capture and inbox for demonstration | SMTP `127.0.0.1:1025`, inbox `127.0.0.1:8025` |

The browser communicates with the helpdesk API. The API makes the external AI request, calls the local TOPdesk simulator over HTTP, and sends email to Mailpit using MailKit. SQLite does not require a separate database server.

## 3. Report and ticket lifecycle

1. The reporter provides name, email, location, title and description. The form presents validation and progress during submission. The API also validates the request. Report title and description are limited to 150 and 4,000 characters, respectively.
2. The API checks the submission key and a fingerprint derived from normalized report details. A duplicate returns the existing record. SQLite unique indexes enforce these constraints when submissions overlap. Similar reports with different content may form separate tickets.
3. A new report is stored as `Processing`. The backend checks the input, snapshots the saved classification configuration and obtains an assessment. Recognized physical incidents use a dedicated local rule.
4. The backend sets the priority and decides whether review is needed. A valid report without a review condition goes to the TOPdesk simulator automatically. Once the simulator returns an ID, the ticket is stored as `Created`.
5. A reviewer can approve or reject a `NeedsHumanReview` ticket. Approval calls the simulator and stores the returned ID. Rejection records `Rejected`. The detail screen also supports closing and deleting local tickets.
6. When a ticket is created, the backend attempts a single SMTP notification for that creation. The overview uses responses to update its state and fetches its list when the overview opens. The in-app bell shows recent loaded tickets with browser-local read state.

| Status | Meaning |
| --- | --- |
| `Processing` | Intake has been recorded and the decision is in progress. A process interruption can leave this state behind. |
| `NeedsHumanReview` | A reviewer must decide or retry the simulated external creation. |
| `Created` | The simulator supplied a confirmed external reference. |
| `Rejected` | The reviewer declined the pending request. |
| `Closed` | The ticket was closed through its detail actions. |

## 4. Classification and priority policy

The model returns a category, proposed priority, business impact, urgency, summary, suggested resolution, priority rationale and human review flag. Categories are Hardware, Network, Software, Access Management, IT Security and Other. The backend validates the response schema, enum values and text lengths before use.

Business impact measures the affected scope. Individual applies to a single user, Department applies to a team or department, and Organization applies to company-wide impact. Urgency measures how soon work is blocked or degraded and whether a workaround exists. The saved matrix provides reference priorities for Cloudflare and determines priority for local analysis, with these defaults.

| Business impact | Low urgency | Medium urgency | High urgency |
| --- | --- | --- | --- |
| Individual | Low | Low | Medium |
| Department | Medium | Medium | High |
| Organization | Medium | High | Critical |

The editor can change each of the nine priority values and maintain up to ten classification examples. Each example consists of a fictional scenario, an impact and an urgency. New reports use the saved configuration, with the same snapshot used for the AI prompt and the recorded matrix recommendation. Existing tickets retain the decisions recorded when they were processed.

The AI uses examples and the matrix as guidance. The backend applies the validated Cloudflare priority and records both that choice and the matrix recommendation. The prompt asks Cloudflare for concrete reasons when the priorities differ. A priority difference alone allows automatic ticket creation. The Mock analyzer estimates impact and urgency using local keyword rules. Under the default matrix, a printer issue with an alternative is Low, and a department outage stopping work is High. A phishing report maps to IT Security and a forgotten password to Access Management.

Recognized physical injury, fire or physical damage invokes a local Critical-priority rule. The rule checks supported phrases and simple qualifiers. The matrix editor exposes whether these cases create the simulated ticket automatically. This setting defaults to enabled. Credential findings and prompt injection still require review.

## 5. Exceptions and operational behavior

| Condition | Result |
| --- | --- |
| Recognized prompt injection | The backend skips Cloudflare, produces a local assessment and requests review. |
| Recognized credentials in report text | The backend skips Cloudflare, produces a local assessment and requests review. |
| AI asks for review or returns Other | The assessment stays visible and the ticket goes to review. |
| AI timeout, upstream HTTP failure or invalid output | A local preliminary assessment is recorded and sent to review. The configured AI timeout defaults to 300 seconds. |
| TOPdesk simulator times out, returns an HTTP error or sends an invalid response | The assessment remains available without a confirmed external ID. Review permits another attempt. The simulator derives the same reference from the same internal ID. |
| SMTP fails after creation | Ticket creation stands. The notification outcome is stored as `Failed`. A separate email retry queue is outside the current scope. |
| API stops during intake | A `Processing` record may need investigation. The prototype does not run a background reconciliation job. |

A new ticket creation email is sent after automatic creation or manual approval. The template includes the simulated reference, category, priority, analysis source, status and a local link. Pending review, rejection and duplicates do not send a new creation email. SMTP is bounded to five seconds. Mailpit captures the message locally, and `Sent` records the successful SMTP interaction. The prototype does not send an additional email for anomalies.

## 6. Information handling and auditability

- **Boundaries.** Cloudflare receives the masked issue and illustrative examples as data in the user message, while backend rules and the priority matrix are supplied separately. Separate reporter fields remain in the local database. The model has no integration tools. The backend rejects responses containing recognized sensitive or suspicious text. Pattern-based detection can miss novel wording and obfuscation, so external classification may still be affected by prompt injection.
- **Local records.** SQLite stores original intake fields, analysis, priority, reason, lifecycle status, external ticket ID, notification outcome and timestamps, plus the matrix and classification examples. The demo database is a local file and is not encrypted by the application.
- **Operations logs.** Serilog writes to the console and rolling files in the repository-root `logs/` directory. The file sink rolls daily or at 10 MiB and retains up to 14 files. Structured messages record identifiers, status, timing, response codes and sanitized failure types where applicable. Application logging omits report bodies, AI response bodies, reporter email and API tokens. Logs are operational evidence and do not provide a complete immutable audit trail.
- **Access and secrets.** The current API is intended for loopback use with fictional data. It has no production authentication or role-based authorization. Cloudflare credentials stay in server-side local settings or environment variables. Keep local secrets, data and logs outside source control.

## 7. Interface contracts

| API operation | Expected behavior |
| --- | --- |
| `GET /api/health` | Returns the selected AI provider and local configuration readiness. |
| `POST /api/tickets` | Validates and processes a report. A newly stored result returns HTTP 201 and a duplicate returns HTTP 200 with the existing result. |
| `GET /api/tickets` | Returns a bounded page with search and priority parameters. The overview loads up to 100 tickets for its local display, search and filters. |
| `GET /api/tickets/{id}` | Returns intake details, classification, current status and notification outcome. |
| `POST /api/tickets/{id}/approve` or `/reject` | Resolves a ticket awaiting human review. |
| `POST /api/tickets/{id}/close` and `DELETE /api/tickets/{id}` | Close or remove a local record. Processing records are protected from these operations. |
| `GET /api/priority-matrix` and `PUT /api/priority-matrix` | Read or replace the nine-cell matrix, physical incident setting and example list. Validation rejects incomplete or invalid settings. |
| `GET /api/mock-topdesk/tickets` | Projects up to 100 locally confirmed simulated tickets. The simulator POST endpoint returns a deterministic reference from the internal ticket ID. |

## 8. Customer acceptance scenarios

| Scenario | Expected demonstration |
| --- | --- |
| Printer with a working alternative | Low priority under the default matrix. |
| Department network outage that stops work | High priority under the default matrix. |
| Phishing message and forgotten password in separate reports | IT Security and Access Management categories, respectively. |
| Recognized physical incident | Critical priority. The automatic creation setting controls whether a supported case is created immediately or waits for review. |
| Matrix change and new example | The editor saves both settings. A new report uses the edited policy, and Cloudflare receives the saved example when Cloudflare handles the report. |
| Exact duplicate | The same ticket record is returned. A second creation email is not sent. |
| Prompt injection or invalid AI response | Local assessment and review. The report cannot give the AI authority to perform external actions. |
| TOPdesk timeout | No confirmed external ID in the result. The assessment stays visible and can be retried through review. |
| Mailpit running and then unavailable | A new created ticket yields a captured message when SMTP succeeds. When SMTP is unavailable, the ticket persists and the notification shows Failed. |
| File logging | A newly started backend writes diagnostic events to the terminal and repository-root log folder. |

## 9. Production scope

Production deployment would require role enforcement, a live TOPdesk contract, authorized mail delivery, data protection and retention controls, integration monitoring, and recovery procedures for incomplete work. This specification describes prototype behavior and its acceptance scenarios. Operational steps are in the [user guide](USER-GUIDE.md). Observed tests and limitations are recorded in the [demo and verification notes](DEMO.md).
