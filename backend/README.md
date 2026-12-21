# AgriSense MVC
Run from backend/AgriSense.Web with dotnet run (https://localhost:7217, old HTTP URL redirects)
Set INFLUXDB_READ_TOKEN in process or Windows user environment. Scope to AI read only.
Local loopback only. ASP.NET Core Identity protects pages, API and SignalR. Cloud v3 SQL reads enabled devices from environment. Rolling 7 days capped at 25000 points. Sync every 20 seconds plus query duration, with backoff on errors. SignalR signals browsers to reload the cached window. Data older than 120 seconds is stale.
2026-12-19: build passed, five routes HTTP 200, 18 historical rows in weekly CSV plus header. Browser showed SignalR connection, empty hour, weekly aggregates. Soil ADC zero across all 18. No new hardware sample verified.

Run deployment/setup-gmail.ps1 with Windows PowerShell first. Enter the sender Gmail address and its Google App Password. The script stores the sender and DPAPI-encrypted secret in user environment variables. The web process must run as that Windows user. Use /register to create an account and confirm the emailed OTP. Use /otp/reset for password recovery. Codes expire after 10 minutes. Reissue after 60 seconds invalidates the previous code. Five wrong guesses block the account OTP flow for 15 minutes.

SQLite accounts.db in the local application data folder holds accounts, device bindings and calibration. Never publish this folder. Users can register, confirm their email, pair a device and view its readings. The legacy esp32-garden stream is visible to signed-in users for the course demonstration. Select a device on /devices. Relative moisture uses clamped 100*(raw-dry)/(wet-dry). CSV retains raw data.

Public hosting, real SMTP delivery and physical calibration remain unverified.

Pairing (local demo). Provision a trusted ESP32 with the updated firmware and its own write credential for AI. Keep the read token on the server. At 115200 baud send PAIR with newline, then paste the displayed code in /devices within 10 minutes. The board stores its random station ID in NVS. Erasing NVS creates a different identity. The app stores one owner per paired station. /plants supports one active plant per sensor and plants with no device. History for a paired device starts at claim time and the current plant view starts at association. Shared bucket writers must be trusted because InfluxDB write access permits arbitrary device tags.
PlatformIO build succeeded 2026-12-19 for esp32doit-devkit-v1 (espressif32 6.12.0). No COM device detected. Upload, actual sensor readings and live pairing pending. See docs/hardware.md.
