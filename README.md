# AgriSense AI
Open-source IoT plant monitor using ESP32, DHT11, resistive soil sensor, InfluxDB Cloud and an ASP.NET Core MVC website.

[Website](https://agrisenseai-001-site1.ftempurl.com/) · [Project report](docs/AgriSense_Project_Report.pdf) · [Hardware](docs/hardware.md) · [Architecture](docs/architecture.md) · [Deployment](deployment/README.md)

## Status
The MVC dashboard reads InfluxDB Cloud 2 and uses SignalR and Identity. Visitors can view the project homepage. After email confirmation, users can pair a device and see their own live readings, history and analytics. Public shared readings are not enabled yet. AI models and their evaluation remain future work. Physical hardware verification is still required. The team report is in docs/.

## Start
1. Open firmware/AgriSense/AgriSense.ino in Arduino IDE. Copy secrets.example.h to secrets.h and fill your own local values. Install ESP32 board package, DHT sensor library, Adafruit Unified Sensor, ReadyMail, ESP_SSLClient, InfluxDB Client for Arduino.
2. Confirm board and pins; see docs/hardware.md. Select COM port and upload. Serial Monitor 115200.
3. Verify InfluxDB writes and each notification independently. Authorize CallMeBot and subscribe to ntfy topic. Gmail requires 2-step verification and App Password.
4. Run `dotnet run --project backend/AgriSense.Web/AgriSense.Web.csproj` and open `https://localhost:7217/`. Configure `INFLUXDB_READ_TOKEN` for live data and follow backend/README.md for local SMTP setup.

## Architecture
ESP32 -> InfluxDB Cloud -> ASP.NET Core MVC + SignalR -> browser. Python FastAPI anomaly detection, forecasting and a LangGraph assistant are planned, not deployed. Gmail/Telegram/ntfy are firmware outputs. The backend reads InfluxDB with a separate read-only token; never expose tokens to the browser. SignalR broadcasts newly polled records.

## Repository layout

| Directory | Purpose |
|---|---|
| `firmware/` | ESP32 sensor, calibration and alerts |
| `backend/` | MVC website, accounts, device pairing and live readings |
| `docs/` | Hardware, architecture and implementation notes |
| `deployment/` | Local and hosting instructions |
| `docs/AgriSense_Project_Report.pdf` | Project report and team names |

Local secrets, databases, archives and compiled output are excluded from publication. Each account sees only its paired devices. No sensor data or AI metrics are fabricated.
