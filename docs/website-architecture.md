# Website implementation architecture

## Verified project constraints

- ESP32 DevKit V1 is the intended board. Physical wiring and firmware behavior still need bench verification.
- The existing InfluxDB account is Cloud Serverless with storage engine v3. An `AI` bucket exists with 30-day retention. No new token or write has been made for this project.
- Preserve course sheets 6–9 and ReadyMail SMTP STARTTLS with App Password.
- Never put credentials in source control or browser code. Keep firmware secrets in `secrets.h` and server secrets in environment variables.

## Application boundaries

The website uses ASP.NET Core MVC with Areas. Each Area contains its controllers, views, and view models. Shared domain models, service contracts, service implementations, InfluxDB adapters, SignalR hubs, and background workers remain in separate top-level folders. Controllers call services through interfaces and do not query InfluxDB or call AI providers directly.

Initial Areas are Dashboard, Readings, Devices, and Admin. Analytics and Assistant Areas can be added when their data and services are ready. Shared layout and components live under `Views/Shared`. Route names include the Area to avoid collisions.

## Interface and accessibility

The MVC site ships with Arabic and English from its first usable version. Use ASP.NET Core localization resources for server-rendered labels, validation messages, and dates. Localize client-side status text through a small server-provided dictionary rather than hard-coded strings. Arabic pages use `lang="ar"` and `dir="rtl"`; English pages use `lang="en"` and `dir="ltr"`. Keep device IDs, units, and timestamps unambiguous in both languages.

Provide light and dark themes with CSS custom properties. Honor the operating system preference for a first visit, then save an explicit choice for return visits. Apply the theme before the page paints to avoid a visible flash. Ensure chart colors, status indicators, focus states, and form controls work in both themes and do not rely on color alone to convey sensor state.

Services expose stable typed contracts such as `IReadingService`, `IDeviceStatusService`, and `IAnalysisService`. The reading contract includes device ID, measurement timestamp, ingestion timestamp where available, raw sensor fields, and field quality. AI results use separate response types that include model version, evaluation status, generated time, and input data window. The dashboard can show unavailable AI states without depending on an AI process.

AI integration will be a server-side adapter behind `IAnalysisService`. A later Python service can implement anomaly detection and forecasting over bounded historical data, while the MVC application remains responsible for authentication, authorization, and presentation. The assistant is a separate optional adapter with read-only data tools. No LLM call is needed for ordinary measurement requests.

The ASP.NET Core application owns authentication, authorization, dashboard APIs, SignalR, settings, and server-side InfluxDB access. It must use a read-scoped token. The browser only calls authenticated application endpoints.

The firmware writes `environment` measurements tagged by device, with `temperature`, `humidity`, and `soil_raw` fields. The server normalizes query results into a typed reading with device ID, measurement timestamp, and individual field availability. InfluxDB Cloud Serverless v3 queries use a supported SQL endpoint. Do not implement the Cloud TSM Flux endpoint for this account.

An `IReadingRepository` boundary separates InfluxDB queries from controllers and background services. It supports latest, bounded history, and readings since a timestamp. Query windows, row counts, and timeouts are bounded. A polling worker tracks the most recent reading per device and sends new readings to authorized SignalR clients. On initial load or reconnect, the browser fetches the latest reading and history through the API.

The dashboard shows UTC measurement time converted to the viewer's timezone, data age, stale status, missing fields, raw soil value, and unavailable states. It never invents samples or turns raw soil ADC values into a percentage before calibration.

## Security principles adapted from DigitalDomeGaming

- Default-deny authorization for private pages and APIs, with explicit public endpoints only where needed.
- ASP.NET Core Identity for users. Device write credentials and InfluxDB tokens are separate from user sessions.
- CSRF validation on state-changing browser forms, secure HttpOnly cookies, and restrictive SameSite settings.
- Rate limits on login, device ingestion if introduced, and expensive history queries.
- CSP with local static assets and request nonces where inline scripts are necessary. No secrets in client JavaScript.
- Validate device IDs, date ranges, row limits, and settings server-side. Check device ownership on every query and SignalR subscription.
- Structured logs exclude passwords, tokens, raw authorization headers, and private telemetry payloads.
- Integration tests cover authorization, IDOR, rate limits, empty data, stale data, and SignalR reconnect behavior. CI builds, tests, and scans dependencies.

DigitalDomeGaming's checkout, coupon, order, and payment rules do not apply to sensor monitoring. Security controls will be adapted to this project's real threat model.

## Delivery sequence

1. Build the authenticated web shell, typed reading model, bounded repository interface, and empty-data states.
2. Add InfluxDB Serverless v3 SQL adapter with read-only token from environment variables. Verify against the existing account without creating data.
3. Add history charts, CSV export, stale status, and SignalR updates. Verify reconnect and duplicate suppression.
4. Add local settings and calibration records. Keep original ADC values alongside any derived percentage.
5. Connect verified firmware readings and document hardware, SMTP, Telegram, and ntfy results separately.
6. Add rules for missing and unusual readings. Train forecasting models only after sufficient real time-series data exists and compare with persistence using chronological evaluation.
7. Add an optional LangGraph assistant with read-only tools and an explicitly selected LLM provider. The core dashboard does not require a paid LLM service.
8. Add Docker, CI, and deployment configuration. External deployment and paid services require separate approval.

## Open evidence

DigitalDomeGaming was available locally and its audit report was reviewed. RetailPlatform was not found in the local directories searched. Its exact conventions and prior discussion have therefore not been copied or claimed as verified.
