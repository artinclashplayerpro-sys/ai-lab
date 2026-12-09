# راهنمای استقرار RahVPN v0.8.0-beta

**نسخه**: 0.8.0-beta Standalone  
**تاریخ به‌روزرسانی**: 2026-12-09  
**مخاطب**: کاربران Windows x64  
**سطح مهارت**: متوسط (نیاز به دسترسی Administrator)

---

## فهرست مطالب

1. [پیش‌نیازها](#پیش‌نیازها)
2. [دانلود و استخراج](#دانلود-و-استخراج)
3. [بازسازی Executable (ضروری)](#بازسازی-executable-ضروری)
4. [نصب و راه‌اندازی](#نصب-و-راه‌اندازی)
5. [تست عملکردی](#تست-عملکردی)
6. [عیب‌یابی](#عیب‌یابی)
7. [حذف و پاک‌سازی](#حذف-و-پاک‌سازی)

---

## پیش‌نیازها

### سخت‌افزار
- **CPU**: x64 (64-bit) processor
- **RAM**: حداقل 2 GB (پیشنهاد 4 GB+)
- **Storage**: 150 MB فضای خالی
- **Network**: اتصال اینترنت فعال

### سیستم‌عامل
- **Windows 10** (64-bit) - Build 1809 یا جدیدتر
- **Windows 11** (64-bit) - تمام نسخه‌ها
- **دسترسی Administrator**: ضروری برای TUN driver

### نرم‌افزارها (برای بازسازی)
یکی از موارد زیر:

**گزینه A: Visual Studio 2022 (پیشنهادی)**
- دانلود: https://visualstudio.microsoft.com/downloads/
- نسخه: Community (رایگان) یا بالاتر
- Workloads مورد نیاز:
  - ✅ `.NET desktop development`
  - ✅ `.NET Framework 4.8 targeting pack`
- اندازه: ~8 GB

**گزینه B: Build Tools for Visual Studio 2022 (سبک‌تر)**
- دانلود: https://visualstudio.microsoft.com/downloads/#build-tools-for-visual-studio-2022
- نسخه: Build Tools 2022
- Components مورد نیاز:
  - ✅ `.NET Framework 4.8 SDK`
  - ✅ `MSBuild`
- اندازه: ~2 GB

### ابزارهای اختیاری (پیشنهادی)
- **DebugView (Sysinternals)**: برای مشاهده Debug logs
  - دانلود: https://learn.microsoft.com/en-us/sysinternals/downloads/debugview
  - نسخه: v4.90 یا جدیدتر
  - اندازه: 500 KB

---

## دانلود و استخراج

### مرحله 1: دانلود بسته‌ها

دو فایل ZIP موجود است:

#### 1.1. بسته Standalone (ضروری)
```
نام فایل: RahVPN-Windows-x64-0.8.0-beta-Standalone.zip
اندازه: 36 MB
محتویات: 
  - VPN-Engine-v8.exe (executable کامپایل شده از Linux)
  - VPN-Engine-v8.exe.config (تنظیمات)
  - Newtonsoft.Json.dll (کتابخانه JSON)
  - engines/aether.exe (Aether v2.4.0)
  - engines/sing-box.exe (sing-box v1.14.7)
  - engines/wintun.dll (Wintun v0.14.1)
  - README-fa.md, CHANGELOG-fa.md, LICENSE
```

#### 1.2. بسته Source Code (اختیاری)
```
نام فایل: RahVPN-0.8.0-beta-Source.zip
اندازه: 134 KB
محتویات: تمام 49 فایل C# + پروژه
```

### مرحله 2: استخراج

1. **انتخاب مسیر**:
   - پیشنهاد: `C:\VPN-Test\` یا `C:\RahVPN\`
   - **مهم**: از مسیرهای با فضای خالی یا کاراکترهای غیرانگلیسی اجتناب کنید
   - **نکته**: مسیر کوتاه‌تر مشکلات کمتری ایجاد می‌کند

2. **استخراج فایل**:
   - راست‌کلیک روی `RahVPN-Windows-x64-0.8.0-beta-Standalone.zip`
   - انتخاب `Extract All...` یا استفاده از 7-Zip/WinRAR
   - Destination: `C:\VPN-Test\`

3. **Unblock فایل‌ها** (بسیار مهم):
   
   **گزینه A: GUI (فایل به فایل)**
   ```
   برای هر فایل .exe و .dll:
   1. راست‌کلیک → Properties
   2. تب General → پایین صفحه
   3. اگر "Unblock" checkbox دیده شد → ✅ علامت بزنید
   4. Apply → OK
   ```

   **گزینه B: PowerShell (تمام فایل‌ها)**
   ```powershell
   # اجرا در PowerShell با دسترسی Administrator
   cd C:\VPN-Test\
   Get-ChildItem -Recurse | Unblock-File
   ```

### مرحله 3: بررسی ساختار فایل

```
C:\VPN-Test\
├── VPN-Engine-v8.exe                  # 227 KB
├── VPN-Engine-v8.exe.config           # 1 KB
├── Newtonsoft.Json.dll                # 700 KB
├── README-fa.md                       # 15 KB
├── CHANGELOG-fa.md                    # 10 KB
├── LICENSE                            # 1 KB
└── engines\
    ├── aether.exe                     # 10-12 MB
    ├── sing-box.exe                   # 20-25 MB
    └── wintun.dll                     # 454 KB
```

**چک‌لیست**:
- [ ] تمام 6 فایل اصلی موجود هستند
- [ ] اندازه فایل‌ها مطابق بالا است
- [ ] پوشه `engines` با 3 فایل موجود است
- [ ] تمام فایل‌ها unblocked شده‌اند

---

## بازسازی Executable (ضروری)

**چرا این مرحله ضروری است؟**

Executable موجود (`VPN-Engine-v8.exe`) در Linux با Mono Compiler ساخته شده است. برای عملکرد بهینه در Windows با .NET Framework 4.8، باید با MSBuild در Windows بازسازی شود.

**توجه**: این مرحله نیاز به Visual Studio 2022 یا Build Tools دارد.

### روش A: Visual Studio 2022 (پیشنهادی)

#### مرحله 1: بازکردن Solution
```
1. Visual Studio 2022 را اجرا کنید
2. File → Open → Project/Solution
3. مسیر را وارد کنید:
   C:\VPN-Test\src\app\RahVPN.csproj
   یا
   C:\VPN-Test\RahVPN.sln (اگر موجود است)
4. منتظر باز شدن پروژه بمانید (10-30 ثانیه)
```

#### مرحله 2: تنظیم Configuration
```
1. بالای صفحه، کنار دکمه Start:
   - Configuration: Release (نه Debug)
   - Platform: x64 (نه Any CPU)
2. اگر x64 موجود نیست:
   - Configuration Manager → Active solution platform
   - New → x64 → OK
```

#### مرحله 3: بازسازی
```
1. منو: Build → Rebuild Solution
2. Output window را مشاهده کنید:
   - انتظار: "Rebuild All: 1 succeeded, 0 failed"
   - Warnings: 7-11 warning (عادی است، قابل نادیده‌گرفتن)
   - Errors: باید 0 باشد
3. زمان build: 10-60 ثانیه (بسته به سخت‌افزار)
```

#### مرحله 4: کپی Executable
```
1. مسیر output:
   C:\VPN-Test\src\app\bin\x64\Release\VPN-Engine-v8.exe

2. کپی به مسیر اصلی:
   Copy از: src\app\bin\x64\Release\VPN-Engine-v8.exe
   Paste به: C:\VPN-Test\VPN-Engine-v8.exe
   (فایل قدیمی 227 KB را جایگزین کنید)

3. بررسی اندازه فایل جدید:
   - انتظار: 227-230 KB (مشابه قبل)
   - اگر بسیار متفاوت است (مثلاً 50 KB یا 500 KB)، build را دوباره اجرا کنید
```

### روش B: MSBuild Command Line (پیشرفته)

#### مرحله 1: بازکردن Developer Command Prompt
```
1. Start Menu → تایپ کنید: "Developer Command Prompt for VS 2022"
2. راست‌کلیک → Run as Administrator
3. یا از PowerShell:
   & 'C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\Tools\VsDevCmd.bat'
```

#### مرحله 2: Navigate به پروژه
```cmd
cd C:\VPN-Test\src\app
```

#### مرحله 3: Restore NuGet Packages
```cmd
nuget restore RahVPN.csproj -ConfigFile ..\..\NuGet.Config
```

انتظار:
```
Restoring NuGet packages...
Feeds used:
  C:\VPN-Test\_nuget\packages

Installing Newtonsoft.Json 13.0.3.
Committing restore...
Assets file has not changed. Skipping assets file writing.
Restore completed in 2 sec.
```

#### مرحله 4: Build
```cmd
msbuild RahVPN.csproj /t:Rebuild /p:Configuration=Release /p:Platform=x64
```

انتظار:
```
Microsoft (R) Build Engine version 17.x
...
Build succeeded.
    7 Warning(s)
    0 Error(s)

Time Elapsed 00:00:15.23
```

#### مرحله 5: کپی Executable
```cmd
copy bin\x64\Release\VPN-Engine-v8.exe ..\..\VPN-Engine-v8.exe
```

### عیب‌یابی Build

#### خطا: "The target framework 'net48' is not installed"
```
حل:
1. Visual Studio Installer را اجرا کنید
2. Modify → Individual Components
3. جستجو: ".NET Framework 4.8"
4. ✅ .NET Framework 4.8 targeting pack
5. Install
```

#### خطا: "Could not load file or assembly 'Newtonsoft.Json'"
```
حل:
1. بررسی NuGet.Config در C:\VPN-Test\NuGet.Config
2. اطمینان از وجود پوشه _nuget\packages
3. اجرای دستور restore:
   nuget restore -ConfigFile ..\..\NuGet.Config
```

#### Warning: "Consider app.config remapping"
```
این warning عادی است و نیازی به رفع ندارد.
Build موفق است.
```

---

## نصب و راه‌اندازی

### مرحله 1: راه‌اندازی DebugView (پیشنهادی)

DebugView برای مشاهده Debug logs استفاده می‌شود و troubleshooting را بسیار آسان‌تر می‌کند.

```
1. دانلود DebugView از Sysinternals
2. استخراج Dbgview.exe به C:\Tools\DebugView\
3. راست‌کلیک → Run as Administrator
4. منو: Capture
   - ✅ Capture Win32
   - ✅ Capture Global Win32
   - ✅ Enable Verbose Kernel Output (اختیاری)
5. منو: Edit → Filter/Highlight
   - Include: RahVPN|Aether|sing-box|NetworkHelper|WintunHelper
   - Apply
```

### مرحله 2: تنظیم Windows Defender (ضروری)

aether.exe و sing-box.exe ممکن است به عنوان "potentially unwanted program" شناسایی شوند.

**گزینه A: افزودن Exclusion (پیشنهادی)**
```
1. Settings → Update & Security → Windows Security
2. Virus & threat protection → Manage settings
3. Exclusions → Add or remove exclusions
4. Add an exclusion → Folder
5. انتخاب: C:\VPN-Test\engines\
6. OK
```

**گزینه B: غیرفعال‌سازی موقت (برای تست)**
```
1. Windows Security → Virus & threat protection
2. Manage settings
3. Real-time protection: OFF
4. توجه: بعد از تست دوباره فعال کنید
```

### مرحله 3: اولین اجرا

```
1. مسیر: C:\VPN-Test\
2. راست‌کلیک روی VPN-Engine-v8.exe
3. Run as Administrator
4. اگر UAC prompt ظاهر شد: Yes
5. اگر Windows Defender SmartScreen ظاهر شد:
   - More info → Run anyway
```

**انتظارات**:
- پنجره اصلی RahVPN باز می‌شود (2-5 ثانیه)
- وضعیت: "آماده برای اتصال"
- 4 حالت (Mode) در dropdown قابل مشاهده است
- هیچ خطایی نمایش داده نمی‌شود

**DebugView Output** (اگر فعال باشد):
```
[WintunHelper] IsAvailable check:
  engines path: C:\VPN-Test\engines\
  wintun.dll path: C:\VPN-Test\engines\wintun.dll
  File exists: True
  File size: 454656 bytes
[WintunHelper] Wintun is available

[EngineOrchestrator] Constructor called
  BaseDirectory: C:\VPN-Test\
  aetherExePath: C:\VPN-Test\engines\aether.exe
  singBoxExePath: C:\VPN-Test\engines\sing-box.exe
[EngineOrchestrator] Constructor successful
```

### مرحله 4: اولین اتصال (Test)

```
1. Mode: WireGuard (پیش‌فرض)
2. دکمه "اتصال" را بزنید
3. منتظر progress messages بمانید:
   - "شروع اتصال با پروتکل WireGuard..."
   - "Aether SOCKS5 proxy راه‌اندازی شد."
   - "پیکربندی sing-box تولید شد."
   - "رابط TUN راه‌اندازی و تأیید شد."
   - "اتصال با موفقیت برقرار و تأیید شد."
4. وضعیت تغییر می‌کند به: "متصل - WireGuard"
5. زمان اتصال: 10-20 ثانیه
```

**DebugView Output** (نمونه کامل):
```
[EngineOrchestrator] ConnectAsync called
  Mode: WireGuard
  Endpoint: 162.159.192.1:2408
[EngineOrchestrator] Using standard connection

[AetherEngine] GetArguments called
  Transport mode: wg
[EngineBase] Starting process:
  Path: C:\VPN-Test\engines\aether.exe
  Args: --bind 127.0.0.1:1819 --endpoint 162.159.192.1:2408 --mode wg
[Aether] Process started with PID: 12345

[AetherEngine] Testing SOCKS5 on 127.0.0.1:1819
[AetherEngine] Sending SOCKS5 greeting: 05 01 00
[AetherEngine] Received SOCKS5 response: 05 00
[AetherEngine] SOCKS5 handshake successful

[SingBoxEngine] Generating config at: C:\Users\...\AppData\Local\Temp\singbox-xxx.json
[SingBoxEngine] Config generated successfully

[WintunHelper] Verify called: True
[SingBoxEngine] Starting sing-box
[EngineBase] Starting process:
  Path: C:\VPN-Test\engines\sing-box.exe
  Args: run -c C:\Users\...\AppData\Local\Temp\singbox-xxx.json
[sing-box] Process started with PID: 12346

[SingBoxEngine] Checking TUN interface presence...
[SingBoxEngine] Network interfaces found: 5
  Interface: Ethernet (Ethernet, Up, Operational)
  Interface: Wi-Fi (Wireless80211, Up, Operational)
  Interface: RahVPN (Unknown, Up, Operational) ← MATCH
[SingBoxEngine] TUN interface 'RahVPN' found: True

[SingBoxEngine] Testing DNS resolution...
[SingBoxEngine] DNS test: Resolved google.com to 2 addresses
[SingBoxEngine] DNS resolution: True

[EngineOrchestrator] ConnectStandardAsync successful
```

### مرحله 5: تست اتصال

بعد از اتصال موفق:

**A. تست Browser**
```
1. مرورگر را باز کنید
2. به سایت‌های زیر بروید:
   - https://www.google.com (باید باز شود)
   - https://1.1.1.1/cdn-cgi/trace (باید warp=on نشان دهد)
   - https://isna.ir (باید باز شود - تست split-tunnel)
```

**B. تست Command Line**
```cmd
# بررسی TUN interface
ipconfig /all
# باید "RahVPN" را ببینید با IP 172.19.0.1

# بررسی DNS
nslookup google.com
# Server باید 198.18.0.2 باشد

# بررسی Routing
route print
# باید default route از طریق RahVPN باشد
```

**C. تست DNS Leak**
```
سایت: https://www.dnsleaktest.com
انتظار: DNS servers مربوط به Cloudflare یا WARP
```

### مرحله 6: قطع اتصال

```
1. دکمه "قطع اتصال" را بزنید
2. منتظر 2-5 ثانیه بمانید
3. وضعیت تغییر می‌کند به: "آماده برای اتصال"
4. بررسی cleanup:
   tasklist | findstr /i "aether sing-box"
   # نباید چیزی نشان دهد
```

---

## تست عملکردی

برای تست کامل تمام ویژگی‌ها، به سند زیر مراجعه کنید:

📄 **TESTING-CHECKLIST.md** - 13 تست جامع با چک‌لیست‌های دقیق

خلاصه تست‌های اصلی:
- ✅ تست 1: Engine Discovery
- ✅ تست 2-4: تمام 4 حالت پروتکل
- ✅ تست 5: Fallback chain (Mode 4)
- ✅ تست 6: Disconnect و cleanup
- ✅ تست 7: Network stability (بدون false disconnect)
- ✅ تست 8-13: Performance, DNS leak, error codes

---

## عیب‌یابی

### مشکل: خطای RAH-E1001 "Engine Not Found"

**علائم**:
```
پیام خطا: "فایل‌های موتور (aether.exe، sing-box.exe، wintun.dll) در مسیر مورد انتظار یافت نشد."
کد خطا: RAH-E1001
```

**بررسی DebugView**:
```
[WintunHelper] IsAvailable check:
  wintun.dll path: C:\VPN-Test\engines\wintun.dll
  File exists: False    ← مشکل
```

**راه‌حل**:
1. بررسی وجود پوشه `engines\`:
   ```cmd
   dir C:\VPN-Test\engines\
   # باید 3 فایل را نشان دهد
   ```
2. اگر پوشه وجود ندارد، ZIP را دوباره استخراج کنید
3. بررسی antivirus quarantine:
   - Windows Security → Protection history
   - اگر فایل‌ها quarantine شده‌اند → Restore
4. اضافه کردن exclusion به Windows Defender

### مشکل: Timeout در هنگام اتصال

**علائم**:
```
پیام: "Connecting..." بیش از 30 ثانیه
هیچ پیامی در DebugView
```

**بررسی**:
1. **Firewall blocking**:
   ```
   Windows Firewall → Allowed apps
   آیا VPN-Engine-v8.exe مجاز است؟
   ```
2. **Port conflict (1819)**:
   ```cmd
   netstat -ano | findstr :1819
   # اگر چیزی نشان داد، port در حال استفاده است
   ```
   راه‌حل: برنامه‌ای که port 1819 را استفاده می‌کند close کنید

3. **Endpoint در دسترس نیست**:
   ```cmd
   ping 162.159.192.1
   # باید پاسخ بدهد
   ```

### مشکل: خطای RAH-E2001 "Aether Startup Failed"

**علائم**:
```
پیام: "Aether engine خطا در شروع داد."
کد: RAH-E2001
```

**بررسی DebugView**:
```
[EngineBase] Starting process:
  Path: C:\VPN-Test\engines\aether.exe
[Aether] Process started with PID: 0    ← مشکل
```

**راه‌حل**:
1. بررسی وجود aether.exe:
   ```cmd
   dir C:\VPN-Test\engines\aether.exe
   # اندازه: 10-12 MB
   ```
2. اجرای دستی:
   ```cmd
   cd C:\VPN-Test\engines
   aether.exe --bind 127.0.0.1:1819 --endpoint 162.159.192.1:2408 --mode wg
   # پیام خطا را بخوانید
   ```
3. بررسی antivirus blocking
4. اجرای مجدد به عنوان Administrator

### مشکل: خطای RAH-E3001 "sing-box Startup Failed"

**علائم**:
```
Aether راه‌اندازی می‌شود، اما sing-box خطا می‌دهد
```

**بررسی DebugView**:
```
[Aether] SOCKS5 handshake successful
[SingBoxEngine] Starting sing-box
[sing-box] Process started with PID: 0    ← مشکل
```

**راه‌حل**:
1. بررسی Wintun driver:
   ```cmd
   sc query wintun
   # باید در حال اجرا باشد
   ```
2. اجرای دستی sing-box:
   ```cmd
   cd C:\VPN-Test\engines
   sing-box.exe run -c C:\path\to\config.json
   # config.json را از %TEMP% پیدا کنید
   ```
3. نصب مجدد Wintun:
   - Device Manager → Network adapters
   - Uninstall "RahVPN" adapter
   - اجرای مجدد VPN-Engine-v8.exe

### مشکل: False Disconnect (Network Change Detection)

**علائم**:
```
اتصال برقرار می‌شود، اما بعد از چند ثانیه قطع می‌شود
پیام: "Network change detected, reconnecting..."
```

**بررسی DebugView**:
```
[NetworkHelper] [BASE] RahVPN    ← مشکل! باید [SKIP] باشد
[NetworkEpoch] Network signature changed:
  Previous (v1): ...
  Current (v2): ...    ← Version تغییر کرد
[NetworkEpoch] IsCurrent check: False    ← باعث disconnect می‌شود
```

**راه‌حل**:
این نشان می‌دهد که کد NetworkHelper.GetUnderlaySignature() Interface "RahVPN" را به عنوان BASE تشخیص می‌دهد، در حالی که باید آن را SKIP کند.

```
Expected output:
[NetworkHelper] [BASE] Ethernet (Ethernet, Up, Operational)
[NetworkHelper] [SKIP] RahVPN (Unknown, Up, Operational)    ← صحیح
```

اگر این مشکل را دیدید:
1. DebugView logs را ذخیره کنید
2. به developer گزارش دهید
3. فعلاً از Mode 4 استفاده نکنید (مشکل در Mode 1-3 کمتر است)

### مشکل: DNS Leak

**علائم**:
```
dnsleaktest.com DNS server واقعی ISP را نشان می‌دهد
```

**بررسی**:
```cmd
nslookup google.com
# Server باید 198.18.0.2 باشد، نه DNS واقعی ISP
```

**راه‌حل**:
1. بررسی TUN interface:
   ```cmd
   ipconfig /all
   # آیا "RahVPN" با IP 172.19.0.1 موجود است؟
   ```
2. بررسی sing-box logs در DebugView:
   ```
   [SingBoxEngine] TUN interface 'RahVPN' found: True    ← باید True باشد
   [SingBoxEngine] DNS resolution: True    ← باید True باشد
   ```
3. reconnect

---

## حذف و پاک‌سازی

### حذف کامل RahVPN

```
1. اگر متصل هستید:
   - دکمه "قطع اتصال"
   - منتظر cleanup بمانید

2. بستن برنامه:
   - File → Exit
   - یا Alt+F4

3. بررسی process cleanup:
   tasklist | findstr /i "VPN-Engine aether sing-box"
   # اگر چیزی نشان داد:
   taskkill /F /IM aether.exe
   taskkill /F /IM sing-box.exe
   taskkill /F /IM VPN-Engine-v8.exe

4. حذف TUN adapter (اختیاری):
   - Device Manager → Network adapters
   - راست‌کلیک روی "RahVPN" → Uninstall device
   - ✅ Delete the driver software for this device
   - OK

5. حذف Wintun driver (اختیاری):
   sc delete wintun

6. حذف پوشه:
   rmdir /S /Q C:\VPN-Test\

7. حذف Windows Defender exclusion:
   Settings → Windows Security → Exclusions
   حذف C:\VPN-Test\engines\
```

### حذف موقت (برای بازنصب)

```
فقط قطع اتصال و بستن برنامه کافی است.
فایل‌ها و driver باقی می‌مانند.
```

---

## سؤالات متداول (FAQ)

### آیا نیاز به نصب WARP Client دارم؟
خیر. این نسخه standalone است و هیچ وابستگی خارجی ندارد.

### آیا می‌توانم RahVPN را از USB اجرا کنم؟
بله، اما نیاز به دسترسی Administrator برای نصب Wintun driver دارید.

### آیا تنظیمات بین restarts ذخیره می‌شوند؟
بله، در `VPN-Engine-v8.exe.config` ذخیره می‌شوند.

### آیا می‌توانم چند نمونه RahVPN اجرا کنم؟
خیر. فقط یک نمونه به دلیل محدودیت port 1819 و TUN interface.

### چگونه می‌توانم لاگ‌ها را ذخیره کنم؟
از DebugView: File → Save As → `rahvpn-debug-YYYYMMDD.log`

### پشتیبانی از IPv6؟
بله، sing-box از IPv6 پشتیبانی می‌کند.

---

## منابع

- **مستندات فنی**: `DEBUG-LOGGING-GUIDE.md`
- **چک‌لیست تست**: `TESTING-CHECKLIST.md`
- **تاریخچه تغییرات**: `CHANGELOG-fa.md`
- **وضعیت پروژه**: `STATUS.md`
- **کانال تلگرام**: https://t.me/rahvpnconnect

---

**تهیه‌کننده**: RahVPN Development Team  
**نسخه راهنما**: 1.0  
**تاریخ**: 2026-12-09
