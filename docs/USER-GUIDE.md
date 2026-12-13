# Helpdesk operating guide

## Start the local demo

On Windows, install the .NET 10 SDK and Node.js 24 LTS. Use the [fresh Windows setup guide](CLOUDFLARE.md) for cloning, dependency restoration and optional Cloudflare credentials. Run each component in its own PowerShell window.

| Component | Working directory | Command | Address |
| --- | --- | --- | --- |
| Backend and TOPdesk simulator | `backend/Eatrend.Helpdesk.Api` | `dotnet run --no-launch-profile --urls http://127.0.0.1:5099` | [API health](http://127.0.0.1:5099/api/health) |
| Angular frontend | `frontend` | `npm.cmd start -- --host 127.0.0.1 --port 4200` | [Helpdesk](http://127.0.0.1:4200/) |
| Mailpit | Directory containing `mailpit.exe` | `.\mailpit.exe --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025 --database mailpit.db` | [Local inbox](http://127.0.0.1:8025/) |

Download and extract the [official Mailpit Windows archive](https://github.com/axllent/mailpit/releases) if needed. If Mailpit was installed under your profile during setup, start it from `%LOCALAPPDATA%/AIHelpdesk/mailpit`. Start Mailpit before submitting a report that should send an email. Keep all services on loopback and use fictional records.

For a demo without network AI, run `$env:PlanningAI__Provider = 'Mock'` in the backend window before starting it. For Cloudflare, enter the account ID and token in the ignored backend file `cloudflare.Local.json`, then restart the API. Health reports the selected provider and whether the settings are present. A newly submitted ticket with analysis source `Cloudflare` confirms validated external output for that ticket.

## Submit and manage tickets

1. Open the helpdesk and choose the new-ticket button. Enter a fictional name, email and location, then a short title and a description. Describe who is affected, what work is blocked and whether there is a workaround.
2. Submit once and wait for the outcome. A normal result gets a simulated `HD-…` reference. An identical submission returns the existing ticket. The overview loads when you enter it, and successful ticket actions update the displayed state.
3. If the result requires review, read the category, priority, analysis source and reason. Approve to create the simulated external ticket, or reject if it should not be created. Review and retry are also available on the ticket detail screen when the ticket remains reviewable.
4. Open ticket details to see analysis and email status. Close or delete a ticket using the available detail actions. Deletion removes the local record, including its appearance in the simulator list.
5. Use search, priority filtering and pagination in the overview. The notification bell shows recent loaded tickets and stores its read state in the current browser.

## Manage prioritization

Open **Priority matrix** from the overview. Rows represent the scope of impact and columns represent urgency. The defaults are shown below.

| Impact | Low urgency | Medium urgency | High urgency |
| --- | --- | --- | --- |
| Individual | Low | Low | Medium |
| Department | Medium | Medium | High |
| Organization | Medium | High | Critical |

- Edit a cell to choose the priority for that combination. Changes apply to new reports after **Save changes**.
- Under **Classification examples**, add or edit a fictional scenario, select impact and urgency, and save. Cloudflare sees the examples as classification guidance. For a validated Cloudflare assessment, ticket details show the selected AI priority, its rationale and the matrix recommendation. The matrix determines priority in local analysis. The editor supports up to ten examples, each up to 200 characters.
- The **Physical incidents** setting controls automatic simulated ticket creation for locally recognized physical incidents. These always receive Critical priority. Turning the setting off routes them to review. Credential and prompt-injection safeguards also require review.

Example runs include a printer with a working alternative, a department network outage that stops work, a phishing message and a forgotten password. An ordinary report about a printer with an alternative should be Low under the default matrix. A department outage that stops work should be High.

## Check delivery and investigate failures

| What you see | Where to look |
| --- | --- |
| Ticket awaiting approval | Read the reason and analysis source on the ticket. An AI failure, an explicit review request or a safety check can require review. An AI priority difference alone allows automatic creation. |
| `Cloudflare` configuration missing | Check the account ID and Workers AI token in the local backend settings. Restart the backend after edits. |
| `LocalFallback` | Check the backend log for the correlated AI timeout, rejection or HTTP failure. Recognized prompt injection also uses a local assessment. |
| No simulated external ID after an attempted creation | Check the TOPdesk HTTP status or timeout in the backend log. Check that the simulator uses the running API address, then retry from the review action when available. |
| Email status `Sent` | Open Mailpit and find the subject containing the `HD-…` ID. `Sent` means the local SMTP interaction completed. |
| Email status `Failed` | Check that Mailpit is listening on port 1025 and inspect the backend warning. The existing ticket remains created. Historical failed alerts are not resent automatically. |
| Email status `NotSent` or `Skipped` | Pending and rejected tickets do not send a creation email. `Skipped` means the SMTP host was unset when a created ticket reached the notification step. |
| Matrix visible but read-only | Restart the backend from the updated workspace, then select **Retry**. |
| Ticket stays in `Processing` after a crash or interruption | Use the backend logs and stored ticket history to investigate before resubmitting. There is no background recovery worker. |

## Run automated tests and create a visible demo ticket

Run the backend and frontend suites from the repository root in PowerShell. Install the frontend dependencies with `npm.cmd ci` in the frontend folder if needed.

```powershell
dotnet test backend/Eatrend.Helpdesk.Tests/Eatrend.Helpdesk.Tests.csproj -c Release

Push-Location frontend
npm.cmd test -- --watch=false
Pop-Location
```

To run only the AI priority workflow tests:

```powershell
dotnet test backend/Eatrend.Helpdesk.Tests/Eatrend.Helpdesk.Tests.csproj -c Release --filter FullyQualifiedName~AiPriorityWorkflowTests
```

These workflow tests create temporary tickets in an in-memory SQLite database and simulate the Cloudflare and TOPdesk responses. They verify the ticket status, external ID and priority. The running helpdesk keeps its own database, so its overview shows only tickets submitted to its API.

To create a visible demo ticket, start the backend in Mock mode, the frontend and Mailpit as described above. Open **New ticket** and use fictional details, such as **Demo User**, `demo@example.test` and **Demo office**. Enter **Printer unavailable** as the title and **One printer is unavailable. Another printer is working.** as the description. Use a distinct description if you already submitted that case. Under the default matrix, expect Low priority, a `Created` ticket with an `HD-…` reference and a creation email in Mailpit if SMTP succeeds.

## Local files and shutdown

- **Backend logs** are written to the terminal and to `logs/helpdesk-YYYYMMDD.log` at the repository root. Files roll daily or at 10 MiB and the sink retains up to 14 files. Search by ticket ID or correlation ID. From the repository root, `Get-ChildItem .\logs\helpdesk-*.log | Sort-Object LastWriteTime -Descending | Select-Object -First 1 | Get-Content -Tail 30` shows the latest lines.
- **Helpdesk data** is in `backend/Eatrend.Helpdesk.Api/helpdesk-demo.db` with the documented launch commands. Stop the API before making a file copy, and keep the copy outside Git. **Mailpit data** is in the database selected by its start command.
- Stop the three foreground services with **Ctrl+C** in their own terminals. If Mailpit was started in the background, it remains available for the next local run.

See the [customer specification](CUSTOMER-SPECIFICATION.md) for workflow rules, integration boundaries and acceptance scenarios.
