# AgriSense AI

Monitor a plant with an **ESP32**, a **DHT11** and a resistive soil sensor. AgriSense sends measurements to **InfluxDB Cloud** and displays live readings, history and analysis in an **ASP.NET Core MVC** website.

> Internet of Things · INF4103 · Level 4 · Fall 2026 · Badr University in Assiut

**Live website** [AgriSense AI](https://agrisenseai-001-site1.ftempurl.com/) · **Report** [Project PDF](docs/AgriSense_Project_Report.pdf)

## What the project covers

| Topic | What you can explore |
|---|---|
| Live monitoring | Temperature, air humidity and raw soil readings |
| History and analysis | Time windows, charts and CSV export |
| Devices and plants | Account registration, email confirmation and ESP32 pairing |
| Alerts | Dry soil warnings and recovery through configured channels |
| Future AI | Moisture forecasts and irrigation recommendations after evaluation |

The website associates devices with accounts. A visitor can explore the homepage and create an account. Real readings appear after a device is paired with that account. A public shared readings view is not currently enabled.

## Technologies

| Layer | Technologies |
|---|---|
| Hardware and firmware | ESP32 DevKit V1, Arduino C++, DHT11, LM393 soil sensor, Wi-Fi |
| Data | InfluxDB Cloud 2 and Flux queries |
| Website | C#, .NET 10, ASP.NET Core MVC, Razor, SignalR and ASP.NET Core Identity |
| Local accounts | SQLite |
| Notifications | Gmail SMTP with App Password, Telegram and optional ntfy |

## Run locally

Install the .NET 10 SDK, then run from the repository root.

```powershell
dotnet run --project backend/AgriSense.Web/AgriSense.Web.csproj
```

Open `https://localhost:7217/`. Configure a separate `INFLUXDB_READ_TOKEN` on your machine to display live data. For email confirmation, follow the [backend setup](backend/README.md).

For the ESP32, copy `firmware/AgriSense/secrets.example.h` to `firmware/AgriSense/secrets.h` and enter your own Wi-Fi and InfluxDB write credentials. Open `firmware/AgriSense/AgriSense.ino` in Arduino IDE. Install the ESP32 board package, DHT sensor library, Adafruit Unified Sensor, ReadyMail, ESP_SSLClient and InfluxDB Client for Arduino. Confirm the GPIO4 and GPIO34 wiring in the [hardware guide](docs/hardware.md) before upload. Use Serial Monitor at 115200 baud.

## Project topics

Firmware · Sensor calibration · InfluxDB integration · MVC website · Account and device pairing · Live updates · Alerts · Future AI

## Documentation

- [Project report](docs/AgriSense_Project_Report.pdf)
- [Hardware and wiring](docs/hardware.md)
- [Architecture](docs/architecture.md)
- [Website setup](backend/README.md)
- [Deployment notes](deployment/README.md)

## Team

| Member | Student ID |
|---|---|
| Ali Omar | 2023025430 |
| Zizi Mostafa | 2023019652 |
| Shaza Abdulnasser | 2023017083 |
| Methal Safwat | 2023026929 |

Course instructor Dr. Hany H. Ahmed · Teaching assistants Safi and Maha

## Current limits

Soil readings remain raw ADC values until a probe is calibrated. The AI forecast and decision support are planned, with no trained model or evaluation results claimed. The project report distinguishes observations from tests that still need recorded evidence. Local credentials, account databases and course sheets are excluded from this repository.
