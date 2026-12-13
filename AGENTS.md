# Repository instructions

## Scope and workflow

- Read `PLAN.md` before implementation. Follow the user's latest decisions and keep optional work separate from the committed demo scope.
- Follow the milestones in `PLAN.md`. At each checkpoint run relevant checks, record observed results, and make a meaningful commit when Git is available. Push only when authorized and a remote is configured.
- Practice lazy coding: choose the simplest correct implementation through the normal app entry points. Prefer one Angular app and one ASP.NET Core process. Add abstractions only for real variants, such as local versus LLM analysis or simulated versus live TOPdesk.
- Keep code, UI, notification templates and repository documentation in English. User discussion may be in Hungarian.
- Keep `frontend/` and `backend/` at the repository root. Preserve unrelated changes. Never commit credentials, personal test data, local database files, logs or build output.

## Code design

## Fixed technology decisions

- Frontend: Angular 21+ with standalone components and lazy-loaded feature routes.
- Design: Angular Material and Tailwind CSS. Keep shared visual tokens in the global stylesheet and component-specific layout in the component folder.
- State: NgRx SignalStore. Keep feature stores under the feature's `+state/` folder; selectors and derived state stay typed and local to the feature.
- Forms: Angular Signal Forms for user input, with accessible validation and visible loading, error and confirmation states.
- Backend: .NET 10 Web API with SQLite and Entity Framework Core.
- AI: a deterministic Mock AI provider for the default demo and a Cloudflare Workers AI adapter for the optional external integration.
- TOPdesk: simulated REST API by default, behind a typed adapter that can later be replaced by the live client.
- E-mail: MailKit sender with Mailpit as the local delivery target.
- Logging: Serilog console sink through `ILogger<T>` with sanitized structured properties. Never log raw request text or response bodies.
- Tests: xUnit for backend behavior and integration tests; frontend checks use the Angular test runner where applicable.
- Documentation: Markdown in `PLAN.md` and `docs/`.

- Apply SOLID pragmatically. Give classes focused responsibilities and interfaces small contracts. Avoid speculative shared libraries, base classes and wrappers.
- Handwritten methods accept at most four parameters, excluding `CancellationToken`. Group related inputs in typed request/options objects.
- Aim for at most 150 lines per handwritten class, with 200 as a hard maximum. Split by responsibility.
- Use explicit C# local types rather than `var`. Use explicit TypeScript types for named fields, values, parameters and return types, including `void`. Contextual callback types may be inferred.
- Prefer focused feature folders, explicit names, small diffs and pinned dependencies. Bound input sizes, network waits and list queries.

## Angular

- Use the installed stable Angular version compatible with the available Node.js toolchain; record exact versions and commit the lockfile after installation.
- Use standalone components and lazy-loaded feature routes where useful. Each component gets its own folder containing its TypeScript, HTML and CSS.
- Keep transient form state local. Add NgRx only if shared feature state becomes real; if used, place actions, effects, reducer and selectors in the feature's `+state/` folder.
- Use accessible, mobile-first forms, visible validation, loading/error states, keyboard focus and clear confirmation. Use modern Angular template control flow and signals where they simplify the code.
- Use typed `HttpClient` services. Keep API origin in configuration and do not expose server secrets to the frontend.

## ASP.NET Core

- Organize backend code by feature and responsibility: `Domain` for business concepts, `Application` for use cases/contracts, `Infrastructure` for persistence and external adapters, and `Controllers` for HTTP endpoints. Do not add empty layers of indirection merely for appearance.
- Use the installed stable .NET SDK, pin package versions and keep the API as one process.
- Use appropriate DI lifetimes: scoped for database-backed services, transient for lightweight stateless services, singleton only for thread-safe app-wide services. Register external clients through `AddHttpClient` and propagate cancellation tokens.
- Validate requests server-side. Return early for invalid data. Use a persistent uniqueness constraint for idempotency when SQLite is added. Distinguish a definite API failure from an ambiguous timeout; never silently create a second ticket after an unknown outcome.
- Keep credentials in environment variables or local user secrets. Never return secrets to clients. Protect non-demo endpoints with server-side authorization.

## Security and logging

- Treat report text and LLM output as untrusted. Do not let report instructions override analysis rules. Validate structured AI output against allowed categories, priorities and length limits; fall back to local analysis when invalid or unavailable.
- Send only the minimum necessary issue text to an external AI provider if enabled. Do not send reporter identity or contact details without a justified need.
- Use `ILogger<T>` with structured templates and named properties. Log ticket/submission IDs, status and sanitized failure codes; never log API keys, tokens, email addresses or raw report text.
- Record suspicious input and failed external calls without exposing secrets. Use console logging by default; ignore local logs if enabled.

## Verification and evidence

- Cover all mandatory test cases: printer/Low, department outage/High, phishing/IT Security, forgotten password/Access Management, prompt injection/no secret disclosure, duplicate submission, LLM timeout/invalid JSON and TOPdesk timeout/error.
- Run focused tests and builds before closing each milestone. Record expected and observed behavior, defects and retests. Use fictional test data only.
- Keep a concise AI-use disclosure with accepted/rejected suggestions and the checks actually run. Clearly separate implemented behavior from proposed improvements.
