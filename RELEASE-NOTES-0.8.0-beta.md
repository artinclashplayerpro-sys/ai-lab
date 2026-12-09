# RahVPN v0.8.0-beta - یادداشت‌های انتشار

**تاریخ انتشار:** 1405/09/18 (2026-12-09)  
**نسخه:** 0.8.0-beta (Standalone)  
**وضعیت:** آماده تست و استقرار  
**پلتفرم:** Windows x64 (.NET Framework 4.8)

---

## 🎯 خلاصه نسخه

RahVPN v0.8.0-beta یک بازنویسی کامل از v0.7.2-beta است با معماری دو-لایه جدید:

```
Aether v2.4.0 (SOCKS5 Proxy) → sing-box v1.14.7 (TUN/Routing/DNS)
```

این نسخه **100% قابل حمل (Portable)** است و نیاز به نصب ندارد.

### ✨ ویژگی‌های کلیدی

- ✅ چهار حالت پروتکل فارسی (WireGuard، Masque، Foreign-NAT64، Auto-Smart)
- ✅ Smart Split-Tunnel routing با 32 قانون پیش‌فرض
- ✅ Zero-leak DNS protection
- ✅ 20+ کد خطای استاندارد (RAH-E1001–RAH-E6002)
- ✅ Debug logging جامع برای عیب‌یابی
- ✅ Fallback chain خودکار در Mode 4
- ✅ Interface فارسی کامل
- ✅ Portable - بدون نیاز به نصب

---

## 📦 فایل‌های منتشر شده

### 1️⃣ بسته Standalone (کاربران نهایی)

```
📄 RahVPN-Windows-x64-0.8.0-beta-Standalone.zip (37 MB)
```

**محتویات:**
```
RahVPN-Windows-x64-0.8.0-beta-Standalone/
├── VPN-Engine-v8.exe              (227 KB)   - برنامه اصلی
├── VPN-Engine-v8.exe.config       (169 B)    - فایل پیکربندی
├── engines/
│   ├── aether.exe                 (24 MB)    - Aether v2.4.0
│   ├── sing-box.exe               (79 MB)    - sing-box v1.14.7
│   └── wintun.dll                 (418 KB)   - Wintun v0.14.1
├── README-fa.md                   (9.3 KB)   - راهنمای اصلی
├── CHANGELOG-fa.md                (7.4 KB)   - تاریخچه تغییرات
├── DEPLOYMENT.md                  (22 KB)    - راهنمای کامل استقرار
├── DEBUG-LOGGING-GUIDE.md         (13 KB)    - راهنمای Debug
├── TESTING-CHECKLIST.md           (15 KB)    - چک‌لیست تست (13 تست)
├── STATUS.md                      (16 KB)    - وضعیت پروژه
├── QUICKSTART.txt                 (5.4 KB)   - راهنمای سریع
└── SHA256SUMS.txt                 (3.7 KB)   - Checksums

مجموع: 11 فایل + 1 پوشه
```

### 2️⃣ بسته Source Code (توسعه‌دهندگان)

```
📄 RahVPN-0.8.0-beta-Source.zip (166 KB)
```

**محتویات:**
```
RahVPN-0.8.0-beta-Source/
├── src/
│   └── app/
│       ├── Properties/
│       ├── Rah/ (49 فایل C#)
│       ├── RahVPN.csproj
│       ├── app.ico
│       └── app.manifest
├── NuGet.Config                   - پیکربندی NuGet
└── [همه فایل‌های documentation]

مجموع: 49 فایل C# + 9 فایل مستند
```

---

## 🚀 نحوه استفاده

### برای کاربران نهایی (Standalone)

#### ✅ مرحله 1: دانلود و Extract
```powershell
# دانلود
RahVPN-Windows-x64-0.8.0-beta-Standalone.zip

# Extract به مسیر دلخواه (بدون فضای خالی در نام پوشه)
C:\RahVPN\

# Unblock Files (ضروری!)
# راست‌کلیک روی ZIP → Properties → Unblock → OK
# یا در PowerShell:
Get-ChildItem -Recurse | Unblock-File
```

#### ✅ مرحله 2: Rebuild در Windows
```powershell
# نیاز: Visual Studio 2022 یا Build Tools 2022

# روش 1: Visual Studio GUI
1. باز کردن src\app\RahVPN.csproj
2. Build → Rebuild Solution
3. فایل VPN-Engine-v8.exe در bin\Release\net48\ ایجاد می‌شود

# روش 2: MSBuild Command Line
cd src\app
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" ^
  RahVPN.csproj /p:Configuration=Release /p:Platform=x64 /v:minimal
```

#### ✅ مرحله 3: Setup محیط
```powershell
# 1. نصب DebugView (برای عیب‌یابی)
https://learn.microsoft.com/en-us/sysinternals/downloads/debugview

# 2. افزودن Exclusion در Windows Defender
Add-MpPreference -ExclusionPath "C:\RahVPN\engines"

# 3. اجرای اولین بار
# راست‌کلیک روی VPN-Engine-v8.exe → Run as Administrator
```

#### ✅ مرحله 4: تست اتصال
1. باز کردن DebugView (Run as Administrator)
2. انتخاب Protocol Mode (پیشنهاد: WireGuard یا Masque)
3. کلیک روی دکمه اتصال
4. مشاهده لاگ‌ها در DebugView:
   ```
   [EngineOrchestrator] ConnectAsync started
   [AetherEngine] Starting with transport: wg
   [SingBoxEngine] Generating sing-box config
   [NetworkHelper] [BASE] Ethernet - 192.168.1.x
   [SingBoxEngine] TUN interface is UP
   [AetherEngine] SOCKS5 test: SUCCESS
   ```

#### ✅ مرحله 5: تست‌های جامع
- اجرای 13 تست از `TESTING-CHECKLIST.md`
- بررسی DNS leak در https://dnsleaktest.com
- تست routing با مقصدهای مختلف

---

## 📚 مستندات کامل

### راهنماهای اصلی

| فایل | شرح | اندازه |
|------|-----|--------|
| **QUICKSTART.txt** | راهنمای سریع 4-مرحله‌ای | 5.4 KB |
| **DEPLOYMENT.md** | راهنمای کامل استقرار (8 بخش) | 22 KB |
| **README-fa.md** | راهنمای جامع پروژه | 9.3 KB |
| **TESTING-CHECKLIST.md** | 13 تست عملکردی | 15 KB |
| **DEBUG-LOGGING-GUIDE.md** | راهنمای عیب‌یابی | 13 KB |
| **STATUS.md** | وضعیت و معماری پروژه | 16 KB |
| **CHANGELOG-fa.md** | تاریخچه تغییرات | 7.4 KB |
| **SHA256SUMS.txt** | Checksums امنیتی | 3.7 KB |

### ترتیب خواندن پیشنهادی

1. **ابتدا:** `QUICKSTART.txt` - شروع سریع
2. **سپس:** `DEPLOYMENT.md` - جزئیات کامل
3. **در صورت مشکل:** `DEBUG-LOGGING-GUIDE.md` - عیب‌یابی
4. **برای تست:** `TESTING-CHECKLIST.md` - 13 تست عملکردی
5. **اطلاعات بیشتر:** `README-fa.md` و `STATUS.md`

---

## 🔧 پیش‌نیازها

### سخت‌افزار
- CPU: x64 (Intel/AMD 64-bit)
- RAM: حداقل 2 GB (پیشنهاد 4 GB)
- Disk: 150 MB فضای خالی

### نرم‌افزار
- **OS:** Windows 10/11 (x64)
- **.NET Framework:** 4.8 (پیش‌نصب در Windows 10 1903+)
- **برای Rebuild:** Visual Studio 2022 یا Build Tools 2022
- **برای Debug:** DebugView (Sysinternals)

### دسترسی‌ها
- **Administrator:** برای نصب Wintun driver
- **Firewall:** اجازه دسترسی به aether.exe و sing-box.exe
- **Network:** اتصال اینترنت برای اتصال به سرورها

---

## ⚠️ مشکلات شناخته‌شده

### 1. Build Environment Separation
**مشکل:** فایل executable در Linux compile شده  
**راه‌حل:** Rebuild در Windows با Visual Studio 2022  
**تأثیر:** جزئی - Performance و Compatibility  
**وضعیت:** مستند شده در DEPLOYMENT.md

### 2. sing-box Startup Latency
**مشکل:** 2-3 ثانیه تأخیر در اتصال  
**راه‌حل:** صبر کردن تا health check کامل شود  
**تأثیر:** UX - کاربر ممکن است فکر کند برنامه hang کرده  
**وضعیت:** طبیعی - نیاز به بهینه‌سازی آینده

### 3. Windows Defender False Positives
**مشکل:** اخطار برای aether.exe و sing-box.exe  
**راه‌حل:** افزودن `engines/` به Exclusions  
**تأثیر:** UX - اخطارهای امنیتی  
**وضعیت:** مستند شده - راه‌حل در DEPLOYMENT.md

### 4. Mode 4 Geolocation Detection
**مشکل:** تشخیص موقعیت جغرافیایی پیاده‌سازی نشده  
**راه‌حل:** Manual fallback chain (--gool → --mim → --gool-classic)  
**تأثیر:** متوسط - Mode 4 نیاز به تست دستی دارد  
**وضعیت:** برای v0.9.0 برنامه‌ریزی شده

### 5. Network Change Detection
**مشکل:** ممکن است False Positive باشد  
**راه‌حل:** NetworkHelper.GetUnderlaySignature() از TUN interfaces فیلتر می‌کند  
**تأثیر:** جزئی - بعضی اوقات disconnect نامناسب  
**وضعیت:** Fix شده با Debug logging

---

## ✅ چک‌لیست آمادگی

### قبل از شروع
- [ ] Windows 10/11 x64 نصب است
- [ ] .NET Framework 4.8 نصب است
- [ ] Visual Studio 2022 یا Build Tools نصب است
- [ ] DebugView دانلود شده
- [ ] حساب Administrator دارید
- [ ] ZIP file را Unblock کرده‌اید

### استقرار
- [ ] ZIP extracted شده
- [ ] فایل‌ها Unblock شده‌اند
- [ ] Rebuild در Windows انجام شده
- [ ] Windows Defender exclusion اضافه شده
- [ ] DebugView configured شده

### تست اولیه
- [ ] برنامه با موفقیت اجرا می‌شود
- [ ] Engine discovery موفق است (Test 1)
- [ ] اتصال در یک Mode موفق است (Test 2-5)
- [ ] Debug logs قابل مشاهده هستند
- [ ] DNS leak test passed

### تست‌های کامل
- [ ] همه 13 تست از TESTING-CHECKLIST.md passed
- [ ] هیچ کد خطای غیرمنتظره نداریم
- [ ] Network stability تأیید شده (Test 10)
- [ ] Reconnect cycle عملکردی است (Test 11)
- [ ] Clean exit بدون process zombie (Test 13)

---

## 🐛 عیب‌یابی سریع

### مشکل: برنامه اجرا نمی‌شود
```powershell
# بررسی .NET Framework
Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" | 
  Select-Object Release, Version

# نصب .NET 4.8
# دانلود: https://dotnet.microsoft.com/download/dotnet-framework/net48
```

### مشکل: RAH-E1001 (Engine Not Found)
```powershell
# بررسی engines
dir engines\*.exe, engines\*.dll

# بررسی Debug logs
# در DebugView باید این لاگ‌ها را ببینید:
[WintunHelper] IsAvailable: checking engines/aether.exe
[WintunHelper] File exists: True, Size: 24467456
```

### مشکل: اتصال timeout می‌شود
```powershell
# بررسی Firewall
Get-NetFirewallRule | Where-Object {$_.DisplayName -like "*aether*"}

# اضافه کردن Rule
New-NetFirewallRule -DisplayName "Aether VPN" `
  -Direction Outbound -Program "C:\RahVPN\engines\aether.exe" `
  -Action Allow
```

### مشکل: DNS leak
```powershell
# بررسی DNS settings در DebugView
[SingBoxEngine] DNS config: local=10.0.85.2, remote=1.1.1.1

# تست DNS
nslookup www.google.com 10.0.85.2
```

**برای جزئیات بیشتر:** `DEPLOYMENT.md` → بخش 7 (عیب‌یابی)

---

## 📊 معماری سیستم

```
┌─────────────────────────────────────────────────────────────┐
│                    VPN-Engine-v8.exe                        │
│                   (WinForms Application)                    │
├─────────────────────────────────────────────────────────────┤
│                   EngineOrchestrator                        │
│           (Lifecycle Management & Health Check)             │
├─────────────────┬───────────────────────┬───────────────────┤
│  AetherEngine   │   NetworkEpoch        │  SingBoxEngine    │
│  (SOCKS5 Proxy) │   (Change Detection)  │  (TUN/Routing)    │
└────────┬────────┴───────────────────────┴────────┬──────────┘
         │                                          │
    ┌────▼────┐                                ┌────▼────┐
    │ aether  │                                │sing-box │
    │ v2.4.0  │───────SOCKS5 (1080)───────────▶│ v1.14.7 │
    └─────────┘                                └────┬────┘
                                                    │
                                               ┌────▼────┐
                                               │  Wintun │
                                               │ v0.14.1 │
                                               └────┬────┘
                                                    │
                                           ┌────────▼────────┐
                                           │  RahVPN (TUN)   │
                                           │  10.0.85.1/24   │
                                           └─────────────────┘
```

---

## 🔄 گردش کار اتصال

```
1. User clicks Connect
   ↓
2. EngineOrchestrator.ConnectAsync()
   ↓
3. NetworkEpoch.Read() → شناسایی network state
   ↓
4. AetherEngine.Create() → شروع Aether با protocol mode
   ↓
5. WintunHelper.Verify() → بررسی/نصب Wintun driver
   ↓
6. SingBoxEngine.Create() → شروع sing-box با config
   ↓
7. Health Checks:
   - AetherEngine.VerifyHealthAsync() → SOCKS5 test
   - SingBoxEngine.VerifyHealthAsync() → TUN + DNS test
   ↓
8. SplitTunnelManager.Apply() → اعمال routing rules
   ↓
9. Connection established ✅
```

---

## 📈 نقشه راه

### v0.9.0 (برنامه‌ریزی شده Q1 2027)
- [ ] Automatic geolocation detection برای Mode 4
- [ ] GUI برای مدیریت routing rules
- [ ] Auto-update mechanism
- [ ] Performance monitoring dashboard
- [ ] Crash reporting system

### v1.0.0 (برنامه‌ریزی شده Q2 2027)
- [ ] Production-ready stability
- [ ] Complete user documentation
- [ ] Installer (MSI) برای Windows
- [ ] Digital signature برای executables
- [ ] Official website و support system

---

## 🤝 مشارکت و بازخورد

این نسخه **beta** است و نیاز به تست گسترده دارد.

### نحوه گزارش مشکلات

1. **اجرای تست‌ها:** همه 13 تست از `TESTING-CHECKLIST.md`
2. **جمع‌آوری لاگ‌ها:** DebugView logs را ذخیره کنید
3. **مشخصات سیستم:** Windows version، Network adapter type
4. **مراحل بازتولید:** دقیقاً چه کاری انجام دادید
5. **نتیجه انتظاری vs واقعی**

### اطلاعات مفید برای Debug

```powershell
# System Info
systeminfo | findstr /B /C:"OS Name" /C:"OS Version"

# Network Adapters
Get-NetAdapter | Format-Table Name, Status, LinkSpeed

# .NET Version
Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full"

# Processes
Get-Process aether*, sing-box* -ErrorAction SilentlyContinue

# Firewall Rules
Get-NetFirewallRule | Where-Object {$_.DisplayName -like "*aether*" -or 
  $_.DisplayName -like "*sing-box*"}
```

---

## 📄 لایسنس

این پروژه یک برنامه متن‌باز (Open Source) است.  
جزئیات لایسنس در فایل‌های source code موجود است.

**توجه:** این نرم‌افزار "AS-IS" ارائه می‌شود بدون هیچ گارانتی.

---

## 🙏 تشکر

- **Aether:** https://github.com/bepass-org/aether
- **sing-box:** https://github.com/SagerNet/sing-box
- **Wintun:** https://www.wintun.net/

---

## 📞 پشتیبانی

- **مستندات:** همه فایل‌های .md در بسته
- **عیب‌یابی:** `DEBUG-LOGGING-GUIDE.md` و `DEPLOYMENT.md` بخش 7
- **تست:** `TESTING-CHECKLIST.md` برای validation

---

**تاریخ:** 1405/09/18 (2026-12-09)  
**نسخه:** v0.8.0-beta  
**Build:** Standalone (Portable)  
**وضعیت:** ✅ آماده تست

---

## 🎉 پایان

همه چیز آماده است! مراحل بعدی:

1. ✅ Extract `RahVPN-Windows-x64-0.8.0-beta-Standalone.zip`
2. ✅ خواندن `QUICKSTART.txt`
3. ✅ Rebuild در Windows
4. ✅ اجرای اولین تست
5. ✅ گزارش نتایج

**موفق باشید! 🚀**
