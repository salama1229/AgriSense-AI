#pragma once
#include <Arduino.h>
#if __has_include("secrets.h")
#include "secrets.h"
#else
#include "secrets.example.h"
#endif
static const String stationSSID(WIFI_SSID);
