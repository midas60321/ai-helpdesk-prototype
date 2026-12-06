# Eatrend IT Helpdesk prototype

This repository contains the starting structure for the practical assignment. The application flow is planned in [PLAN.md](PLAN.md); implementation has not started yet.

## Structure

- `frontend/`: Angular web app. Put each component in its own folder under `src/app/features/report-issue/components/`; typed API calls belong in `services/` and contracts in `models/`.
- `backend/Eatrend.Helpdesk.Api/`: ASP.NET Core API. `Domain/` holds business concepts, `Application/` holds use cases and contracts, `Infrastructure/` holds persistence and external adapters, and `Controllers/` holds HTTP endpoints.
- `docs/`: final short documentation, security self-assessment, test evidence and AI-use disclosure.

## Current toolchain

- Angular CLI 21.2.13, Node.js 24.13.0, npm 11.9.0.
- .NET SDK 10.0.401; API targets `net10.0`.

Dependencies have not been installed or restored yet. From `frontend/`, run `npm.cmd install` and then `npm.cmd start` in PowerShell. From `backend/Eatrend.Helpdesk.Api/`, run `dotnet restore` and `dotnet run`. The current app is a scaffold; the report workflow is the next milestone.
