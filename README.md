# AgriSense AI

Monitor a plant with an **ESP32**, a **DHT11** and a resistive soil sensor. AgriSense sends measurements to **InfluxDB Cloud** and displays live readings, history and analysis in an **ASP.NET Core MVC** website.

> Internet of Things · INF4103 · Level 4 · Fall 2026 · Badr University in Assiut

**Live website** [AgriSense AI](https://agrisenseai-001-site1.ftempurl.com/) · **Report** [Project PDF](docs/AgriSense_Project_Report.pdf)

![Circuit connections and data flow](docs/figures/circuit-and-data-flow.png)

## The idea

Watering decisions are easier when the grower can see how the soil changes over time. An ESP32 samples the plant environment and sends each reading to InfluxDB Cloud. The website turns that stream into a dashboard, a searchable history and simple statistics. The soil sensor's ADC value stays visible so it can be calibrated for the actual soil and probe.

```text
DHT11 + soil probe → ESP32 → InfluxDB Cloud → ASP.NET Core MVC → browser
                                      server refresh → SignalR notification
```

## What the project covers

| Topic | What you can explore |
|---|---|
| Live monitoring | Temperature, air humidity and raw soil readings |
| History and analysis | Time windows, charts and CSV export |
| Devices and plants | Account registration, email confirmation and ESP32 pairing |
| Alerts | Dry soil warnings and recovery through configured channels |
| Future AI | Moisture forecasts and irrigation recommendations after evaluation |

The website associates devices with accounts. A visitor can explore the homepage and create an account. Real readings appear after a device is paired with that account. A public shared readings view is not currently enabled.

## A visit to the website

1. Open the homepage to see what AgriSense measures.
2. Register and confirm the emailed one-time code.
3. Pair the ESP32 using the code shown in Serial Monitor, then add a plant and assign the device.
4. Open the dashboard for the latest values. The page refreshes when the server finds new readings.
5. Explore the readings table and analysis chart over one hour, one day or seven days. Export the selected readings as CSV.

The analytics page calculates count, minimum, mean and maximum for available samples. A missing sensor value is shown as unavailable. It is not replaced with an invented number.

## Technologies

| Layer | Technologies |
|---|---|
| Hardware and firmware | ESP32 DevKit V1, Arduino C++, DHT11, LM393 soil sensor, Wi-Fi |
| Data | InfluxDB Cloud 2 and Flux queries |
| Website | C#, .NET 10, ASP.NET Core MVC, Razor, SignalR and ASP.NET Core Identity |
| Local accounts | SQLite |
| Notifications | Gmail SMTP with App Password, Telegram and optional ntfy |

## Firmware and data

The DHT11 supplies temperature and relative air humidity. The LM393 soil module's analog output goes to the ESP32 ADC1 pin. Firmware timestamps and writes the `environment` measurement with `temperature`, `humidity` and `soil_raw` fields. A device tag identifies the stream. The server uses a read-only InfluxDB token. The board uses a separate write token.

Soil calibration takes one dry and one wet reference. The dashboard can then show a relative percentage. The raw ADC value remains available for debugging and re-calibration. Firmware uses separate warning and recovery thresholds to avoid repeated alerts around one boundary.

## Run locally

Install the .NET 10 SDK, then run from the repository root.

```powershell
dotnet run --project backend/AgriSense.Web/AgriSense.Web.csproj
```

Open `https://localhost:7217/`. Configure a separate `INFLUXDB_READ_TOKEN` on your machine to display live data. For email confirmation, follow the [backend setup](backend/README.md).

For the ESP32, copy `firmware/AgriSense/secrets.example.h` to `firmware/AgriSense/secrets.h` and enter your own Wi-Fi and InfluxDB write credentials. Open `firmware/AgriSense/AgriSense.ino` in Arduino IDE. Install the ESP32 board package, DHT sensor library, Adafruit Unified Sensor, ReadyMail, ESP_SSLClient and InfluxDB Client for Arduino. Confirm the GPIO4 and GPIO34 wiring in the [hardware guide](docs/hardware.md) before upload. Use Serial Monitor at 115200 baud.

## Project topics

Firmware · Sensor calibration · InfluxDB integration · MVC website · Account and device pairing · Live updates · Alerts · Future AI

## Current evidence

The team observed readings on the hosted website, and the project report includes a temperature and humidity chart drawn from recorded InfluxDB samples. The report does not claim measured update latency, calibration accuracy or alert delivery rates. Those measurements require a logged trial with the physical board.

![Temperature and humidity from 21 stored samples](docs/figures/recorded-readings.png)

The [21 recorded samples](data/recorded-sample.csv) and their [field definitions](data/README.md) are available for inspection. The chart shows a short observed window, not an AI prediction.

## Challenges and next steps

- **Probe variation** — soil type, salts, placement and corrosion can change a resistive sensor's output. Repeat the dry and wet references when the probe or soil changes.
- **Missing or stale data** — check the serial output, the last InfluxDB write and the dashboard timestamp before interpreting an unchanged value.
- **Sharing readings** — account data is currently scoped to the owner. A future public demo needs a deliberately shared device or dataset.
- **AI decision support** — record watering times and plant context, train a moisture forecast, and compare its predictions with a simple last-value baseline on later days. Recommendations should explain their reason and leave watering under the grower's control.

## Documentation

- [Project report](docs/AgriSense_Project_Report.pdf)
- [Hardware and wiring](docs/hardware.md)
- [Architecture](docs/architecture.md)
- [Website setup](backend/README.md)
- [Deployment notes](deployment/README.md)
- [Recorded data sample](data/README.md)
- [Classroom demonstration procedure](docs/DEMO.md)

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
