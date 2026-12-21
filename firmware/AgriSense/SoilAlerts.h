#pragma once
// Set two distinct raw ADC thresholds after measuring your own soil.
// SOIL_DRY triggers a warning. SOIL_WET clears it after watering.
#ifndef SOIL_DRY
#define SOIL_DRY -1
#endif
#ifndef SOIL_WET
#define SOIL_WET -1
#endif
struct SoilAlerts {
  int dryLimit=SOIL_DRY, wetLimit=SOIL_WET;
  bool dry=false;
  bool configured() const {
    return dryLimit>=0 && dryLimit<=4095 && wetLimit>=0 && wetLimit<=4095 && dryLimit!=wetLimit;
  }
  bool update(int raw) {
    if(!configured() || raw<0 || raw>4095) return false;
    bool before=dry;
    if(dryLimit>wetLimit){
      if(raw>=dryLimit) dry=true;
      else if(raw<=wetLimit) dry=false;
    }else{
      if(raw<=dryLimit) dry=true;
      else if(raw>=wetLimit) dry=false;
    }
    return before!=dry;
  }
};
