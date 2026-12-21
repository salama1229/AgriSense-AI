# Demonstrating the physical system

This is the procedure for a repeatable classroom demonstration. Record the actual values and timestamps during the trial. Do not use generated sensor values as evidence.

1. With power disconnected, confirm the ESP32, DHT11 and soil sensor wiring against [hardware.md](hardware.md). Both sensors use 3.3 V and common ground.
2. Upload the firmware and open Serial Monitor at 115200 baud. Confirm the station identifier, Wi-Fi connection and successful InfluxDB writes.
3. Sign in, pair the station using the one-time code from Serial Monitor and assign it to a plant. Keep the dashboard and readings page open.
4. Record a serial reading and its time. Find the same sample on the website and note the displayed timestamp.
5. Record the dry reference, then the wet reference. Add water away from the board and watch the raw soil reading. Confirm the direction of change before interpreting the calibrated percentage.
6. If email or Telegram alerts are configured, record whether the dry warning and recovery messages arrive. Note the delivery time for each channel independently.

## Evidence to keep

Save a photo of the assembled wiring, a screenshot of Serial Monitor, a CSV export of the observed window, a dashboard screenshot and the alert delivery timestamps. The [project report](AgriSense_Project_Report.pdf) describes which observations are already documented and which measurements remain to be collected.
