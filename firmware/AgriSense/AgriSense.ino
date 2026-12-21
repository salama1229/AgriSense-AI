#include <WiFi.h>
#include <Preferences.h>
#include <esp_system.h>
#include <mbedtls/md.h>
#include <WiFiClient.h>
#include <ESP_SSLClient.h>
#include <HTTPClient.h>
#include <DHT.h>
#include <InfluxDbClient.h>
#include <InfluxDbCloud.h>
#define ENABLE_SMTP

#include <ReadyMail.h>
#include "StationSettings.h"
#include "SoilAlerts.h"
#include "AlertRoots.h"
#include <WiFiClientSecure.h>
#define SMTP_server "smtp.gmail.com"
#define SMTP_Port 587
#define Recipient_name "Ali"
#define DHTPIN 4
#define DHTTYPE DHT11
#define SOIL_MOISTURE_PIN 34
#define SOIL_POWER_PIN 27
// Default: sensor powered continuously from 3.3V; enable only with suitable switching circuit.
#define SWITCHED_SOIL_POWER 0
DHT dht(DHTPIN,DHTTYPE);
WiFiClient basic_client;
ESP_SSLClient tls_client;
void startTLSCallback(bool &success) { success=tls_client.connectSSL(); }
SMTPClient smtp(tls_client,startTLSCallback,true);
void smtpStatusCallback(SMTPStatus status) { Serial.println(status.text); }
InfluxDBClient influx(INFLUXDB_URL,INFLUXDB_ORG,INFLUXDB_BUCKET,INFLUXDB_TOKEN,InfluxDbCloud2CACert);
Point sensorPoint("environment");
bool configured(){
  return stationSSID.length()>0 && stationSSID!="YOUR_WIFI" &&
    strlen(INFLUXDB_TOKEN)>0 && strcmp(INFLUXDB_TOKEN,"YOUR_WRITE_TOKEN");
}
bool online(){
  return WiFi.status()==WL_CONNECTED && time(nullptr)>1700000000;
}
int readSoilRaw(){
  if(SWITCHED_SOIL_POWER){digitalWrite(SOIL_POWER_PIN,HIGH);delay(100);}
  long sum=0;
  for(int i=0;i<10;i++){sum+=analogRead(SOIL_MOISTURE_PIN);delay(10);}
  if(SWITCHED_SOIL_POWER) digitalWrite(SOIL_POWER_PIN,LOW);
  return sum/10;
}
bool sendEmail(const String& messageText){
  tls_client.setClient(&basic_client,false);
  tls_client.setX509Time(time(nullptr));
  tls_client.setCACert(alertRoots);
  smtp.connect(SMTP_server,SMTP_Port,smtpStatusCallback);
  if(!smtp.isConnected()){smtp.stop();return false;}
  smtp.authenticate(sender_email,sender_password,readymail_auth_password);
  if(!smtp.isAuthenticated()){smtp.stop();return false;}
  SMTPMessage msg;
  msg.headers.add(rfc822_from,"ESP32 <" sender_email ">");
  msg.headers.add(rfc822_to,Recipient_name " <" Recipient_email ">");
  msg.headers.add(rfc822_subject,"AgriSense soil moisture alert");
  msg.text.body(messageText.c_str());
  bool sent=smtp.send(msg);smtp.stop();return sent;
}
String urlEncode(const String& s){
  String out; const char* hex="0123456789ABCDEF";
  for(unsigned int i=0;i<s.length();i++){
    unsigned char c=s[i];
    if(isalnum(c)||c=='-'||c=='_'||c=='.'||c=='~') out+=(char)c;
    else if(c==' ') out+='+';
    else {out+='%';out+=hex[c>>4];out+=hex[c&15];}
  }return out;
}
bool sendTelegramMessage(const String& message){
  WiFiClientSecure client;
  client.setCACert(alertRoots);
  HTTPClient http;
  String url=String("https://api.callmebot.com/text.php?user=")+urlEncode(TELEGRAM_USER)+"&text="+urlEncode(message);
  if(!http.begin(client,url))return false;
  int code=http.GET();
  Serial.printf("CallMeBot HTTP: %d\n",code);
  http.end();
  return code>=200 && code<300;
}
void sendNotification(const String& message){
  HTTPClient http;
  if(http.begin(String("https://ntfy.sh/")+NTFY_TOPIC)){int code=http.POST(message);Serial.printf("ntfy HTTP: %d\n",code);http.end();}
}
void sendToInflux(float temperature,float humidity,int soilRaw){
  sensorPoint.clearFields();
  if(!isnan(temperature)) sensorPoint.addField("temperature",temperature);
  if(!isnan(humidity)) sensorPoint.addField("humidity",humidity);
  sensorPoint.addField("soil_raw",soilRaw);
  if(influx.writePoint(sensorPoint)) Serial.println("Written to InfluxDB");
  else Serial.println(influx.getLastErrorMessage());
}
String boardId;
SoilAlerts soilState;
bool filledSetting(const char* value){return *value && !strstr(value,"YOUR_");}
bool emailReady(){return filledSetting(sender_email)&&filledSetting(sender_password)&&filledSetting(Recipient_email);}
bool telegramReady(){return filledSetting(TELEGRAM_USER);}
void checkAlerts(int raw,const String& readings){
  static bool emailDry=false, telegramDry=false;
  static unsigned long lastAttempt=0;
  bool changed=soilState.update(raw);
  bool dry=soilState.dry;
  if(!changed && millis()-lastAttempt<60000UL)return;
  bool mail=emailReady() && emailDry!=dry;
  bool telegram=telegramReady() && telegramDry!=dry;
  if(!changed && !mail && !telegram)return;
  String alert=String(dry?"Warning: Plant needs water!":"Recovery: Soil moisture is normal.")+"\n"+boardId+"\n"+readings;
  if(changed)Serial.println(alert);
  if(mail){
    if(sendEmail(alert))emailDry=dry;
    else Serial.println("Email failed; retry pending");
  }
  if(telegram){
    if(sendTelegramMessage(alert))telegramDry=dry;
    else Serial.println("Telegram failed; retry pending");
  }
  lastAttempt=millis();
}
String hexBytes(const uint8_t *bytes, size_t count){
  String result;
  result.reserve(count*2);
  const char digits[]="0123456789abcdef";
  for(size_t i=0;i<count;i++){
    result+=digits[bytes[i]>>4];
    result+=digits[bytes[i]&15];
  }
  return result;
}
String randomCode(){
  uint8_t bytes[16];
  esp_fill_random(bytes,sizeof(bytes));
  return hexBytes(bytes,sizeof(bytes));
}
bool loadBoardId(){
  Preferences prefs;
  if(!prefs.begin("agrisense",false)) return false;
  boardId=prefs.getString("station","");
  if(!boardId.length()){
    boardId="esp-"+randomCode();
    if(!prefs.putString("station",boardId))boardId="";
  }
  prefs.end();
  return boardId.length()==36 && boardId.startsWith("esp-");
}
int pendingDry=-1;
bool sampleNow=false;
void soilCommand(const String& cmd){
  if(cmd=="READ"){sampleNow=true;return;}
  if(cmd=="DRY"){
    pendingDry=readSoilRaw();
    Serial.printf("Dry sample: %d. Move to moist soil, wait for stability and type WET. CANCEL to abort.\n",pendingDry);
    return;
  }
  if(cmd=="CANCEL"){pendingDry=-1;return;}
  if(pendingDry<0){Serial.println("Type DRY first");return;}
  int wet=readSoilRaw();
  Serial.printf("Wet sample: %d\n",wet);
  if(abs(wet-pendingDry)<100){Serial.println("Insufficient contrast; check probe and repeat DRY then WET");return;}
  int d=(2*pendingDry+wet)/3, w=(pendingDry+2*wet)/3;
  Preferences prefs;
  if(!prefs.begin("agrisense",false) || !prefs.putUInt("limits",(uint32_t(d)<<16)|w)){
    Serial.println("Calibration save failed");return;
  }
  prefs.end();
  soilState.dryLimit=d;
  soilState.wetLimit=w;
  pendingDry=-1;
  Serial.printf("Saved dry=%d wet=%d. Type READ to sample immediately.\n",d,w);
  sampleNow=true;
}
void checkPairing(){
  if(!Serial.available())return;
  String cmd=Serial.readStringUntil('\n');
  cmd.trim();
  cmd.toUpperCase();
  if(cmd=="DRY" || cmd=="WET" || cmd=="CANCEL" || cmd=="READ"){soilCommand(cmd);return;}
  if(cmd!="PAIR")return;
  if(!online()){Serial.println("PAIR requires WiFi and clock sync");return;}
  String code=randomCode();
  uint8_t hash[32];
  const auto *info=mbedtls_md_info_from_type(MBEDTLS_MD_SHA256);
  if(!info||mbedtls_md(info,(const unsigned char*)code.c_str(),code.length(),hash)!=0)return;
  Point proof("agrisense_pairing");
  proof.addTag("device",boardId);
  proof.addField("proof",hexBytes(hash,sizeof(hash)));
  if(influx.writePoint(proof))Serial.println("Pair within 10 min: "+code);
  else Serial.println("Pairing unavailable. Check InfluxDB.");
}
void setup(){
  Serial.begin(115200);dht.begin();pinMode(SOIL_MOISTURE_PIN,INPUT);
  if(SWITCHED_SOIL_POWER){pinMode(SOIL_POWER_PIN,OUTPUT);digitalWrite(SOIL_POWER_PIN,LOW);}
  analogReadResolution(12);
  Serial.setTimeout(250);
  if(!configured()){
    Serial.println("Sensor check only: configure secrets.h for InfluxDB and PAIR.");
    return;
  }
  WiFi.mode(WIFI_STA);
  WiFi.setAutoReconnect(true);
  WiFi.begin(stationSSID.c_str(),WIFI_PASSWORD);
  configTime(0,0,"pool.ntp.org","time.nist.gov");
  if(!loadBoardId()){Serial.println("Station storage unavailable");while(true)delay(1000);}
  Serial.println("Device: "+boardId);
  sensorPoint.addTag("device",boardId);
  Preferences calibration;
  if(calibration.begin("agrisense",true)){
    uint32_t saved=calibration.getUInt("limits",0xffffffffUL);
    calibration.end();
    if(saved!=0xffffffffUL){soilState.dryLimit=saved>>16;soilState.wetLimit=saved&0xffff;}
  }
  if(!soilState.configured())Serial.println("Soil alerts disabled: type DRY then WET to calibrate");
  else Serial.printf("Soil limits dry=%d wet=%d\n",soilState.dryLimit,soilState.wetLimit);
  if(!emailReady())Serial.println("Email not configured");
  if(!telegramReady())Serial.println("Telegram not configured");
}
void loop(){
  static unsigned long previous=0, reconnect=0;
  static bool wasOnline=false;
  bool ready=configured() && online();
  if(configured()){
    checkPairing();
    if(WiFi.status()!=WL_CONNECTED && millis()-reconnect>=20000){
      reconnect=millis();
      WiFi.reconnect();
    }
  }
  if(ready && !wasOnline)Serial.println("WiFi and time ready. Type PAIR with newline.");
  bool justConnected=ready && !wasOnline;
  wasOnline=ready;
  if(!justConnected && millis()-previous<(sampleNow?2200UL:(ready?30000UL:3000UL))){delay(25);return;}
  sampleNow=false;
  previous=millis();
  float t=dht.readTemperature(), h=dht.readHumidity();
  int soil=readSoilRaw();
  String message=String("Garden Sensor Readings\nTemperature: ")+(isnan(t)?String("Unavailable"):String(t)+" C")+"\nHumidity: "+(isnan(h)?String("Unavailable"):String(h)+" %")+"\nSoil Raw: "+String(soil);
  Serial.println(message);
  if(!ready){
    if(configured())Serial.println(WiFi.status()==WL_CONNECTED?"Waiting for NTP":"Waiting for WiFi");
    return;
  }
  sendToInflux(t,h,soil);
  if(pendingDry<0)checkAlerts(soil,message);
#ifdef AGRISENSE_NTFY
  sendNotification(message);
#endif
}
