# Run the helpdesk on a fresh Windows machine

## 1. Install the tools

In PowerShell, install Git, the .NET 10 SDK and Node.js 24 LTS. Use the official installers from [Git](https://git-scm.com/install/windows), [.NET](https://dotnet.microsoft.com/download/dotnet/10.0) and [Node.js](https://nodejs.org/en/download). Node.js includes npm. Open a new PowerShell window after installation.

```powershell
git --version
dotnet --list-sdks
node --version
npm.cmd --version
```

Check for a 10.0 SDK and Node v24. The npm lockfile pins frontend dependencies. A global Angular CLI is unnecessary.

## 2. Get the code and restore dependencies

Clone into your chosen parent folder, or open the existing project folder if you already have the code.

```powershell
git clone https://github.com/midas60321/ai-helpdesk-prototype.git
Set-Location ai-helpdesk-prototype
dotnet restore backend/Eatrend.Helpdesk.Api/Eatrend.Helpdesk.Api.csproj
Push-Location frontend
npm.cmd ci
Pop-Location
```

## 3. Configure Cloudflare Workers AI

From the repository root, copy the example if the local file does not exist.

```powershell
$cloudflareConfig = 'backend/Eatrend.Helpdesk.Api/cloudflare.Local.json'
if (-not (Test-Path $cloudflareConfig)) {
    Copy-Item 'backend/Eatrend.Helpdesk.Api/cloudflare.Local.example.json' $cloudflareConfig
}
git check-ignore $cloudflareConfig
notepad $cloudflareConfig
```

Enter the 32-character Cloudflare Account ID in `Cloudflare.AccountId` and your Workers AI API token in `Cloudflare.ApiKey`. The app uses that token as a Bearer credential. The account ID and token must be for the same account, and the token needs Workers AI permissions. The API endpoint is built automatically. [Cloudflare REST API setup](https://developers.cloudflare.com/workers-ai/get-started/rest-api/)

The local file is Git-ignored. Keep the token there or set it in the API process environment as `Cloudflare__ApiKey`. The variables `Cloudflare__AccountId` and `Cloudflare__Model` also override the file. The default model is `@cf/qwen/qwen3.8-27b`. Restart the API after changing settings.

## 4. Start the API and frontend

Open two PowerShell windows at the repository root. Start the API in the first window. SQLite creates the local database on first run.

```powershell
Set-Location backend/Eatrend.Helpdesk.Api
dotnet run --no-launch-profile --urls http://127.0.0.1:5099
```

Start the UI in the second window.

```powershell
Set-Location frontend
npm.cmd start -- --host 127.0.0.1 --port 4200
```

Open [the helpdesk](http://127.0.0.1:4200/) and [API health](http://127.0.0.1:5099/api/health). Expect `"aiProvider":"Cloudflare"` and `"aiConfigured":true`. Health checks local configuration. To verify a live call, submit a new fictional report such as a single user's printer failure and check the analysis source in ticket details. `Cloudflare` confirms validated external output. `LocalFallback` means the workflow used local analysis and routed the report for review.

To run without external AI, set `$env:PlanningAI__Provider = 'Mock'` in the API window before starting it. To switch back, stop the API with Ctrl+C, run `Remove-Item Env:PlanningAI__Provider`, and restart it.

## 5. Optional local email

Download and extract the Windows build from [Mailpit releases](https://github.com/axllent/mailpit/releases). From its folder, run this in a third window.

```powershell
.\mailpit.exe --listen 127.0.0.1:8025 --smtp 127.0.0.1:1025
```

Open [the Mailpit inbox](http://127.0.0.1:8025/) after creating a ticket. Mailpit captures mail locally. Without Mailpit, ticket creation can still succeed and the notification can show `Failed`.
