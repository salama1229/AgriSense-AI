# AgriSense website

The website is built with C#, .NET 10, ASP.NET Core MVC, Razor, Identity and SignalR. It reads InfluxDB Cloud 2 with a server-side read-only token. Accounts, device bindings, plants and calibration are stored locally in SQLite.

## Start locally

From the repository root, run `dotnet run --project backend/AgriSense.Web/AgriSense.Web.csproj` and open `https://localhost:7217/`. The homepage is public. Registration, device pairing and personal readings require an account. For live readings, set `INFLUXDB_READ_TOKEN` in your local environment and restart the app. Create a token limited to reading the relevant bucket.

Email confirmation and password recovery use a Gmail App Password. Run `deployment/setup-gmail.ps1` in Windows PowerShell to store local sender settings, then restart the app. Keep credentials out of Git and the browser.

## Pages

| Path | Purpose |
|---|---|
| `/` | Project homepage |
| `/account/register` | Create an account and confirm email |
| `/dashboard` | Latest measurements |
| `/readings` | Time-series readings and CSV export |
| `/analytics` | Charts and descriptive statistics |
| `/devices` | Pair a device and set calibration references |
| `/plants` | Add and assign plants |

The monitor polls InfluxDB and caches a rolling window. SignalR signals signed-in browsers to refresh when new records are found. The API checks device ownership before returning readings. A paired device's history is scoped to the account and plant assignment dates. See the [classroom demo](../docs/DEMO.md) for hardware verification steps.
