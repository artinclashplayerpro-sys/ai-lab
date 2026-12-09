# راهنمای Debug Logging - RahVPN v0.8.0-beta

## تغییرات انجام شده

برای troubleshooting مشکلات engine discovery، network detection، و اتصال، **Debug logging جامع** به کلاس‌های زیر اضافه شده است:

### 1. **WintunHelper.cs**
- `IsAvailable()`: لاگ مسیر engines، وجود wintun.dll، و اندازه فایل
- `Verify()`: لاگ نتیجه بررسی و خطاهای احتمالی

### 2. **EngineOrchestrator.cs**
- `Constructor`: لاگ BaseDirectory، مسیر aether.exe و sing-box.exe
- `ConnectAsync()`: لاگ mode، endpoint، و مراحل اتصال
- `ConnectStandardAsync()`: لاگ هر 3 مرحله (Aether start → Config generation → sing-box start)
- `ConnectWithFallbackAsync()`: لاگ fallback chain (gool → mim → gool-classic) و نتیجه هر تلاش
- `DisconnectAsync()`: لاگ مراحل dispose engines
- `IsConnected()`: لاگ وضعیت Aether و sing-box

### 3. **EngineBase.cs**
- `StartAsync()`: لاگ executable path، arguments، working directory، PID، exit code، health check result

### 4. **AetherEngine.cs**
- `Create()`: لاگ mode و endpoint parameters
- `GetArguments()`: لاگ transport mode و generated arguments
- `VerifyHealthAsync()`: لاگ SOCKS5 handshake steps
- `TestSocks5ConnectionAsync()`: لاگ greeting bytes، response bytes، و authentication result

### 5. **SingBoxEngine.cs**
- `GetArguments()`: لاگ config path و generated arguments
- `GenerateConfig()`: لاگ target path و success/failure
- `StartAsync()`: لاگ Wintun verification، config file check
- `VerifyHealthAsync()`: لاگ TUN interface presence و DNS resolution test
- `IsTunInterfacePresent()`: لاگ تمام network interfaces و فیلتر TUN
- `TestDnsResolutionAsync()`: لاگ DNS resolution attempt و result

### 6. **NetworkHelper.cs**
- `GetUnderlaySignature()`: لاگ تمام network interfaces، کدام‌ها BASE و کدام‌ها SKIP شده‌اند، و امضای نهایی

### 7. **NetworkEpoch.cs**
- `Read()`: لاگ تغییرات network signature (قبل و بعد) و version increment
- `IsCurrent()`: لاگ start version، current version، available status، و result

---

## چگونه Debug Logs را ببینیم؟

### روش 1: استفاده از DebugView (توصیه می‌شود)
1. **دانلود DebugView** از Microsoft Sysinternals:
   ```
   https://learn.microsoft.com/en-us/sysinternals/downloads/debugview
   ```

2. **اجرای DebugView به عنوان Administrator**:
   - فایل `Dbgview.exe` را دانلود کنید
   - راست‌کلیک و "Run as administrator" را انتخاب کنید

3. **تنظیمات DebugView**:
   - منوی `Capture` → `Capture Win32` را فعال کنید ✅
   - منوی `Capture` → `Capture Global Win32` را فعال کنید ✅
   - (اختیاری) منوی `Edit` → `Filter/Highlight` → فیلتر `[Rah` یا `[Aether` یا `[sing` را اضافه کنید

4. **اجرای VPN-Engine-v8.exe**:
   - VPN-Engine-v8.exe را به عنوان Administrator اجرا کنید
   - تمام Debug messages در DebugView ظاهر می‌شوند

5. **ذخیره Logs**:
   - منوی `File` → `Save As...` برای ذخیره logs

### روش 2: استفاده از Visual Studio Debugger
1. **باز کردن Solution در Visual Studio**
2. **تنظیم Configuration روی Debug**:
   - Build → Configuration Manager → Active solution configuration → Debug
3. **Build کردن پروژه**: `Build → Rebuild Solution`
4. **اجرای با Debugger**:
   - Debug → Start Debugging (F5)
   - یا Debug → Attach to Process → انتخاب `VPN-Engine-v8.exe`
5. **مشاهده Output**:
   - پنجره Output → Show output from: Debug

### روش 3: استفاده از DebugView++ (Alternative)
1. دانلود از: `https://github.com/CobaltFusion/DebugViewPP`
2. اجرای به عنوان Administrator
3. لاگ‌ها به صورت خودکار capture می‌شوند

---

## نمونه Debug Output

### Engine Discovery (موفق):
```
[WintunHelper] IsAvailable check:
  engines path: C:\VPN-New\engines\
  wintun.dll path: C:\VPN-New\engines\wintun.dll
  File exists: True
  File size: 454656 bytes
[WintunHelper] Wintun is available

[EngineOrchestrator] Constructor called
  BaseDirectory: C:\VPN-New\
  aetherExePath: C:\VPN-New\engines\aether.exe
  singBoxExePath: C:\VPN-New\engines\sing-box.exe
[EngineOrchestrator] Constructor successful
```

### Engine Discovery (ناموفق):
```
[WintunHelper] IsAvailable check:
  engines path: C:\VPN-New\engines\
  wintun.dll path: C:\VPN-New\engines\wintun.dll
  File exists: False
[WintunHelper] ERROR: Wintun driver not found at: C:\VPN-New\engines\wintun.dll
```

### Connection Process (موفق):
```
[EngineOrchestrator] ConnectAsync called
  Mode: WireGuard
  Endpoint: 162.159.192.1:2408

[EngineOrchestrator] Using standard connection
[EngineOrchestrator] ConnectStandardAsync called for mode: WireGuard
[EngineOrchestrator] Step 1: Creating Aether engine

[AetherEngine] Create called
  Mode: WireGuard
  Endpoint: 162.159.192.1:2408
[AetherEngine] GetArguments called
  Transport mode: wg
  Generated arguments: --bind 127.0.0.1:1819 --endpoint 162.159.192.1:2408 wg

[Aether] Starting process...
  Executable: C:\VPN-New\engines\aether.exe
  Arguments: --bind 127.0.0.1:1819 --endpoint 162.159.192.1:2408 wg
  Working Directory: C:\VPN-New\engines\
[Aether] Process started with PID: 12345
[AetherEngine] VerifyHealthAsync called
[AetherEngine] Testing SOCKS5 connection to 127.0.0.1:1819
[AetherEngine] Sent SOCKS5 greeting: 05-01-00
[AetherEngine] Received response: 05-00
[AetherEngine] SOCKS5 handshake successful
[Aether] Health check result: True

[EngineOrchestrator] Step 2: Generating sing-box config
  Config path: C:\Users\...\AppData\Local\Temp\rahvpn-singbox-abc123.json
[SingBoxEngine] GenerateConfig called
  Target path: C:\Users\...\AppData\Local\Temp\rahvpn-singbox-abc123.json
[SingBoxEngine] Config generated successfully

[EngineOrchestrator] Step 3: Starting sing-box engine
[SingBoxEngine] StartAsync called (wrapper)
[SingBoxEngine] Verifying Wintun driver...
[WintunHelper] Verify called
[WintunHelper] Wintun verification successful
[SingBoxEngine] Checking config file: C:\Users\...\AppData\Local\Temp\rahvpn-singbox-abc123.json
  configGenerated: True
  File.Exists: True
[SingBoxEngine] Calling base.StartAsync()...
[SingBoxEngine] GetArguments called
  configPath: C:\Users\...\AppData\Local\Temp\rahvpn-singbox-abc123.json
[SingBoxEngine] Generated arguments: run -c "C:\Users\...\AppData\Local\Temp\rahvpn-singbox-abc123.json"

[sing-box] Starting process...
  Executable: C:\VPN-New\engines\sing-box.exe
  Arguments: run -c "C:\Users\...\AppData\Local\Temp\rahvpn-singbox-abc123.json"
  Working Directory: C:\VPN-New\engines\
[sing-box] Process started with PID: 12346
[SingBoxEngine] VerifyHealthAsync called
[SingBoxEngine] Waiting 1 second for TUN interface creation...
[SingBoxEngine] IsTunInterfacePresent: Looking for 'RahVPN'
[SingBoxEngine] Found 10 network interfaces
  - [BASE] Ethernet (Ethernet, Up)
  - [SKIP] RahVPN (Unknown, Up)
  - [SKIP] Loopback Pseudo-Interface 1 (Loopback, Up)
[SingBoxEngine] TUN interface 'RahVPN' found: True
[SingBoxEngine] TUN interface found, testing DNS resolution...
[SingBoxEngine] TestDnsResolutionAsync: Resolving cloudflare.com...
[SingBoxEngine] DNS resolution: True (2 addresses)
[SingBoxEngine] DNS resolution test: True
[sing-box] Health check result: True

[EngineOrchestrator] ConnectStandardAsync successful
  Current DNS: 198.18.0.2
```

### Network Change Detection (صحیح):
```
[NetworkHelper] GetUnderlaySignature called
[NetworkHelper] Total interfaces found: 5
  [BASE] Ethernet
         Type: Ethernet, Status: Up
         Description: Intel(R) Ethernet Connection
  [SKIP] RahVPN
         Type: Unknown, Status: Up
         Description: Wintun Userspace Tunnel
  [SKIP] Loopback Pseudo-Interface 1
         Type: Loopback, Status: Up
         Description: Software Loopback Interface
[NetworkHelper] Base interfaces selected: 1
[NetworkHelper] Generated signature: {guid}:192.168.1.100:192.168.1.1

[NetworkEpoch] Network signature changed:
  Previous (v0): (empty)
  Current (v1): {guid}:192.168.1.100:192.168.1.1

[NetworkEpoch] IsCurrent check:
  Start version: 1
  Current version: 1
  Available: True
  Result: True
```

### Network Change Detection (تشخیص اشتباه - قبل از Fix):
```
[NetworkHelper] GetUnderlaySignature called
[NetworkHelper] Total interfaces found: 5
  [BASE] Ethernet
  [BASE] RahVPN    ⚠️ اشتباه! TUN interface نباید BASE باشد
[NetworkHelper] Base interfaces selected: 2
[NetworkHelper] Generated signature: {guid1}:...; {guid2}:198.18.0.1:...

[NetworkEpoch] Network signature changed:   ⚠️ False positive!
  Previous (v1): {guid1}:...
  Current (v2): {guid1}:...; {guid2}:198.18.0.1:...

[NetworkEpoch] IsCurrent check:
  Start version: 1
  Current version: 2    ⚠️ Version changed = disconnect!
  Available: True
  Result: False
```

---

## مراحل Troubleshooting

### مشکل: Engine های یافت نمی‌شوند (RAH-E1001)
**چک لیست**:
1. ✅ DebugView logs را بررسی کنید:
   ```
   [WintunHelper] IsAvailable check:
     engines path: ???
     wintun.dll path: ???
     File exists: ???
   ```
2. ✅ مطمئن شوید که ساختار فولدر صحیح است:
   ```
   C:\VPN-New\
   ├── VPN-Engine-v8.exe
   ├── VPN-Engine-v8.exe.config
   └── engines\
       ├── aether.exe
       ├── sing-box.exe
       └── wintun.dll
   ```
3. ✅ فایل‌ها را از Antivirus/Windows Defender استثنا کنید

### مشکل: Aether SOCKS5 proxy راه‌اندازی نمی‌شود
**چک لیست**:
1. ✅ لاگ arguments را بررسی کنید:
   ```
   [AetherEngine] Generated arguments: --bind 127.0.0.1:1819 --endpoint ... ???
   ```
2. ✅ مطمئن شوید port 1819 در دسترس است (نه توسط برنامه دیگری استفاده می‌شود)
3. ✅ لاگ SOCKS5 handshake را بررسی کنید:
   ```
   [AetherEngine] Sent SOCKS5 greeting: 05-01-00
   [AetherEngine] Received response: ???
   ```

### مشکل: sing-box TUN interface ایجاد نمی‌شود
**چک لیست**:
1. ✅ لاگ Wintun verification را بررسی کنید:
   ```
   [WintunHelper] Verify called
   [WintunHelper] Wintun verification: ???
   ```
2. ✅ برنامه را به عنوان Administrator اجرا کنید (TUN driver به privilege نیاز دارد)
3. ✅ لاگ network interfaces را بررسی کنید:
   ```
   [SingBoxEngine] Found ??? network interfaces
   ```

### مشکل: اتصال به صورت تصادفی قطع می‌شود (False Network Changes)
**چک لیست**:
1. ✅ لاگ network signature changes را بررسی کنید:
   ```
   [NetworkEpoch] Network signature changed:
     Previous (v?): ???
     Current (v?): ???
   ```
2. ✅ مطمئن شوید که TUN interface به عنوان BASE detect نمی‌شود:
   ```
   [NetworkHelper] Total interfaces found: ???
     [BASE] Ethernet    ✅ صحیح
     [SKIP] RahVPN      ✅ صحیح (باید SKIP باشد)
     [SKIP] Wintun      ✅ صحیح
   ```
3. ✅ اگر RahVPN به عنوان `[BASE]` نشان داده می‌شود، کد NetworkEpoch.BaseAdapter() را بررسی کنید

---

## Rebuild در Windows

برای اعمال تغییرات Debug logging، باید پروژه را در Windows rebuild کنید:

### با Visual Studio:
1. راه‌اندازی **Visual Studio 2022** (یا 2019)
2. باز کردن `RahVPN.sln`
3. انتخاب **Release** configuration و **x64** platform
4. منوی **Build → Rebuild Solution**
5. فایل compiled در: `src\app\bin\x64\Release\VPN-Engine-v8.exe`

### با MSBuild Command Line:
```cmd
cd C:\path\to\RahVPN\source
"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" ^
  /t:Rebuild ^
  /p:Configuration=Release ^
  /p:Platform=x64 ^
  /v:minimal ^
  src\app\RahVPN.csproj
```

### پس از Build:
1. فایل `src\app\bin\x64\Release\VPN-Engine-v8.exe` را به `_release\RahVPN-Windows-x64-0.8.0-beta-Standalone\` کپی کنید
2. ZIP archive جدید بسازید
3. مستقیماً از release folder اجرا کنید و DebugView را مانیتور کنید

---

## اطلاعات تماس و گزارش مشکل

اگر مشکلی دارید:
1. ✅ DebugView را راه‌اندازی کنید
2. ✅ VPN-Engine-v8.exe را اجرا کنید
3. ✅ تلاش برای اتصال کنید
4. ✅ تمام logs را ذخیره کنید (File → Save As)
5. ✅ فایل لاگ را همراه با توضیحات مشکل ارسال کنید

---

**تاریخ ایجاد**: 2026-12-09  
**نسخه RahVPN**: v0.8.0-beta  
**وضعیت Debug Logging**: ✅ کامل شده (7 فایل اصلاح شده)
