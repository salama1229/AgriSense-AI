# Recorded sensor sample

[`recorded-sample.csv`](recorded-sample.csv) contains 21 consecutive observations from the `esp32-garden` stream in the InfluxDB Cloud `AI` bucket. The samples span 20 December 2026, 21:31:35–21:33:42 UTC. They were exported from the `environment` measurement and used for the charts in the [project report](../docs/AgriSense_Project_Report.pdf).

| Column | Meaning |
|---|---|
| `utc` | Timestamp supplied with the record |
| `temperature_c` | DHT11 air temperature in °C |
| `relative_humidity_pct` | DHT11 relative humidity in % |
| `soil_raw_adc` | Uncalibrated 12-bit soil ADC reading |

The soil value is 4095 throughout this short window. It does not establish a soil moisture percentage or calibration accuracy. This sample is illustrative evidence of stored readings, not a sensor validation dataset or AI training set. It contains no account identifiers or credentials.
