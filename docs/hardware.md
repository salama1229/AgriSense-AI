# Hardware
Classic ESP32 assumed; verify exact model. DHT11 module in user's photo: front-facing S (left) -> GPIO4, middle VCC -> 3.3V, minus (right) -> GND. Soil module AO -> GPIO34, GND -> GND, VCC -> 3.3V in default starter configuration; DO unused. GPIO27 optional switched supply control through suitable transistor, not direct load unless verified safe. Power off before wiring. Calibrate soil dry/wet endpoints before reporting percentage. Raw ADC is not a percentage.

## تجربة اللوحة من PowerShell

افصل USB قبل تعديل التوصيل. اتبع الكتابة على الموديول، خصوصًا لو ترتيب الأطراف مختلف. للوحة DOIT ESP32 DEVKIT V1 ذات 30 طرفًا، وصّل S إلى D4 وAO إلى D34، وغذِّ الموديولين من 3V3 مع أرضي مشترك. وصّل المسبار بمدخل وحدة LM393. اترك DO وD27 بدون توصيل. لا تستخدم VIN لتغذية الحساسات.

من جذر المشروع شغّل الأوامر التالية واستبدل COM5 بالمنفذ الفعلي.

```powershell
.\firmware\board.ps1 ports
.\firmware\board.ps1 upload COM5
.\firmware\board.ps1 monitor COM5
```

في غياب إعدادات الشبكة يعمل فحص محلي كل ثلاث ثوانٍ. راقب تغير Soil Raw بين تربة جافة وأخرى رطبة، ولا تغمر دائرة LM393 أو البوردة. إذا ظلت صفرًا افصل الكهرباء وراجع طرف AO والأرضي والمسبار وخطوط التغذية في البردبورد. تجنّب تشغيل المسبار المقاوم باستمرار بعد الاختبار لتقليل التآكل.

أغلق المراقب باستخدام Ctrl+C. أدخل بيانات شبكة 2.4GHz محليًا. يحتفظ السكربت بتوكن الكتابة الموجود. إذا لم يوجد ملف secrets.h فسيطلب أيضًا إعدادات InfluxDB.

```powershell
.\firmware\board.ps1 configure
.\firmware\board.ps1 upload COM5
.\firmware\board.ps1 monitor COM5
```

انتظر WiFi and time ready ثم Written to InfluxDB. اكتب PAIR بحروف كبيرة واضغط Enter. أدخل الرمز خلال عشر دقائق في https://localhost:7217/devices ثم اربط الجهاز بنبتة في /plants. افتح القياسات من النبتة وانتظر دورة قراءة جديدة ودورة مزامنة الموقع. يبدأ تاريخ النبتة من ربطها. لا تمسح NVS عند تحديث الكود حتى لا يتغير المعرّف. اللوحة تتصل مباشرةً بالسحابة والموقع يحتاج أن يعمل على الكمبيوتر فقط.

يحتوي ملف البرنامج المجمّع بعد الإعداد على بيانات الاتصال الخاصة باللوحة. احتفظ به محليًا. الإشعارات اختيارية عبر AGRISENSE_EMAIL وAGRISENSE_TELEGRAM وAGRISENSE_NTFY وهي معطّلة للتجربة الأولية.
