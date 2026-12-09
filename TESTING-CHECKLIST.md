# چک‌لیست تست عملکردی RahVPN v0.8.0-beta

## پیش‌نیازها

### محیط تست
- [ ] Windows 10/11 x64
- [ ] دسترسی Administrator
- [ ] اتصال اینترنت فعال
- [ ] DebugView راه‌اندازی شده و در حال Capture
- [ ] Antivirus موقتاً غیرفعال یا engines folder در exception list

### ساختار فایل‌ها
```
C:\VPN-Test\
├── VPN-Engine-v8.exe                  (227 KB)
├── VPN-Engine-v8.exe.config
├── Newtonsoft.Json.dll
└── engines\
    ├── aether.exe                     (10+ MB)
    ├── sing-box.exe                   (20+ MB)
    └── wintun.dll                     (454 KB)
```

- [ ] تمام 6 فایل موجود هستند
- [ ] اندازه فایل‌ها صحیح است
- [ ] فایل‌ها unblocked هستند (راست‌کلیک → Properties → Unblock)

---

## تست 1: Engine Discovery و راه‌اندازی اولیه

### مراحل:
1. [ ] DebugView را به عنوان Administrator اجرا کنید
2. [ ] تنظیمات DebugView: `Capture Win32` و `Capture Global Win32` فعال
3. [ ] VPN-Engine-v8.exe را به عنوان Administrator اجرا کنید
4. [ ] منتظر باز شدن پنجره اصلی بمانید (2-5 ثانیه)

### چک‌لیست DebugView Logs:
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

### انتظارات:
- [ ] پنجره اصلی باز می‌شود
- [ ] هیچ خطای RAH-E1001 (Engine Not Found) نمایش داده نمی‌شود
- [ ] logs در DebugView ظاهر می‌شوند
- [ ] تمام 3 engine path صحیح است
- [ ] wintun.dll پیدا شده و اندازه آن 454656 بایت است

### در صورت خطا:
- ❌ **RAH-E1001**: مسیر engines را بررسی کنید، logs را چک کنید
- ❌ **پنجره باز نمی‌شود**: Task Manager را چک کنید، event log Windows را ببینید
- ❌ **Logs ظاهر نمی‌شوند**: DebugView را restart کنید با Run as Administrator

---

## تست 2: Mode 1 - WireGuard (ایران)

### مراحل:
1. [ ] Mode: "WireGuard" را انتخاب کنید
2. [ ] دکمه "اتصال" را بزنید
3. [ ] منتظر پیام‌های progress بمانید
4. [ ] منتظر تغییر وضعیت به "متصل" بمانید (10-20 ثانیه)

### چک‌لیست DebugView Logs:
```
[EngineOrchestrator] ConnectAsync called
  Mode: WireGuard
  Endpoint: 162.159.192.1:2408

[EngineOrchestrator] Using standard connection
[AetherEngine] GetArguments called
  Transport mode: wg

[Aether] Process started with PID: xxxxx
[AetherEngine] SOCKS5 handshake successful

[SingBoxEngine] Config generated successfully
[sing-box] Process started with PID: xxxxx
[SingBoxEngine] TUN interface 'RahVPN' found: True
[SingBoxEngine] DNS resolution: True

[EngineOrchestrator] ConnectStandardAsync successful
```

### چک‌لیست UI:
- [ ] Progress messages به ترتیب نمایش داده می‌شوند:
  1. "شروع اتصال با پروتکل WireGuard..."
  2. "Aether SOCKS5 proxy راه‌اندازی شد."
  3. "پیکربندی sing-box تولید شد."
  4. "رابط TUN راه‌اندازی و تأیید شد."
  5. "اتصال با موفقیت برقرار و تأیید شد."

- [ ] وضعیت تغییر می‌کند به: **"متصل - WireGuard"**
- [ ] آیکون tray به رنگ سبز (connected) تغییر می‌کند
- [ ] دکمه "اتصال" تبدیل به "قطع اتصال" می‌شود

### تست اتصال:
- [ ] مرورگر را باز کنید و به سایت‌های زیر بروید:
  - [ ] `https://www.google.com` - باید باز شود
  - [ ] `https://1.1.1.1/cdn-cgi/trace` - باید `warp=on` یا `warp=plus` نشان دهد
  - [ ] سایت ایرانی (مثلاً `https://isna.ir`) - باید باز شود

### تست DNS:
```cmd
nslookup google.com
# Server باید 198.18.0.2 باشد (sing-box internal DNS)
```

- [ ] DNS server: 198.18.0.2
- [ ] Google.com resolve می‌شود

### تست Network Interfaces:
```cmd
ipconfig /all
# باید interface "RahVPN" را ببینید
```

- [ ] Interface "RahVPN" موجود است
- [ ] IP: 172.19.0.1
- [ ] Subnet: 255.255.255.252
- [ ] MTU: 1408

### در صورت خطا:
- ❌ **Timeout during connection**: Endpoint را بررسی کنید، firewall را چک کنید
- ❌ **SOCKS5 handshake failed**: Port 1819 در دسترس است؟ اجرای مجدد
- ❌ **TUN interface not found**: برنامه را به عنوان Administrator اجرا کنید
- ❌ **DNS resolution failed**: sing-box logs را بررسی کنید

---

## تست 3: Mode 2 - MASQUE (ایران)

### مراحل:
1. [ ] اگر متصل هستید، ابتدا قطع اتصال کنید
2. [ ] Mode: "MASQUE" را انتخاب کنید
3. [ ] دکمه "اتصال" را بزنید
4. [ ] منتظر اتصال بمانید

### چک‌لیست DebugView Logs:
```
[EngineOrchestrator] ConnectAsync called
  Mode: Masque

[AetherEngine] GetArguments called
  Transport mode: masque

[Aether] Process started with PID: xxxxx
[AetherEngine] SOCKS5 handshake successful
```

### انتظارات:
- [ ] اتصال موفقیت‌آمیز است
- [ ] وضعیت: **"متصل - MASQUE"**
- [ ] تست‌های مشابه Mode 1 موفق هستند

---

## تست 4: Mode 3 - AutoSmart (ایران)

### مراحل:
1. [ ] قطع اتصال
2. [ ] Mode: "AutoSmart" را انتخاب کنید
3. [ ] اتصال

### چک‌لیست DebugView Logs:
```
[AetherEngine] GetArguments called
  Transport mode: masque
  # AutoSmart به masque map می‌شود
```

### انتظارات:
- [ ] اتصال موفقیت‌آمیز است
- [ ] وضعیت: **"متصل - AutoSmart"**
- [ ] رفتار مشابه MASQUE

---

## تست 5: Mode 4 - ForeignNat64 با Fallback Chain (خارج از ایران)

**توجه**: این mode فقط خارج از ایران کار می‌کند. اگر در ایران هستید، این تست skip شود.

### مراحل:
1. [ ] قطع اتصال
2. [ ] Mode: "ForeignNat64" را انتخاب کنید
3. [ ] اتصال
4. [ ] منتظر fallback chain بمانید (ممکن است 10-30 ثانیه طول بکشد)

### چک‌لیست DebugView Logs:
```
[EngineOrchestrator] ConnectAsync called
  Mode: ForeignNat64

[EngineOrchestrator] Using fallback chain for ForeignNat64
[EngineOrchestrator] ConnectWithFallbackAsync called
  Fallback chain: gool → mim → gool-classic

[EngineOrchestrator] Trying fallback mode: gool
# اگر gool شکست بخورد:
[EngineOrchestrator] Fallback mode gool failed: ...
[EngineOrchestrator] Waiting 2s before next fallback attempt

[EngineOrchestrator] Trying fallback mode: mim
# ...

[EngineOrchestrator] Fallback mode mim succeeded
```

### انتظارات (خارج از ایران):
- [ ] حداقل یکی از fallback modes (gool/mim/gool-classic) موفق می‌شود
- [ ] وضعیت: **"متصل - ForeignNat64"**
- [ ] IsForeign flag: True

### انتظارات (در ایران):
- [ ] تمام 3 fallback modes شکست می‌خورند
- [ ] خطای RAH-E2018 نمایش داده می‌شود
- [ ] پیام: "اتصال در تمام حالت‌های fallback ... ناموفق بود"

---

## تست 6: قطع اتصال و پاک‌سازی

### مراحل:
1. [ ] در حالی که متصل هستید (Mode 1-3)، دکمه "قطع اتصال" را بزنید
2. [ ] منتظر قطع اتصال بمانید (2-5 ثانیه)

### چک‌لیست DebugView Logs:
```
[EngineOrchestrator] DisconnectAsync called
[EngineOrchestrator] Disposing sing-box engine
[EngineOrchestrator] Disposing Aether engine
[EngineOrchestrator] DisconnectAsync complete, waiting 500ms for cleanup
```

### انتظارات:
- [ ] وضعیت تغییر می‌کند به: **"آماده برای اتصال"**
- [ ] آیکون tray به رنگ خاکستری (disconnected) تغییر می‌کند
- [ ] دکمه "قطع اتصال" تبدیل به "اتصال" می‌شود
- [ ] Interface "RahVPN" از `ipconfig` حذف می‌شود
- [ ] DNS به default system DNS برمی‌گردد

### تست پاک‌سازی کامل:
```cmd
# بررسی که هیچ process باقی نمانده:
tasklist | findstr /i "aether sing-box"
# نباید چیزی نشان دهد
```

- [ ] هیچ process aether.exe باقی نمانده
- [ ] هیچ process sing-box.exe باقی نمانده

---

## تست 7: Network Change Detection (بدون False Positive)

### مراحل:
1. [ ] Mode 1 (WireGuard) را connect کنید
2. [ ] منتظر اتصال کامل بمانید
3. [ ] DebugView logs را مشاهده کنید
4. [ ] 30 ثانیه صبر کنید (بدون هیچ تغییری)
5. [ ] بررسی کنید که disconnect خودکار رخ نمی‌دهد

### چک‌لیست DebugView Logs (در 30 ثانیه):
```
# باید فقط یک بار در ابتدا ببینید:
[NetworkEpoch] Network signature changed:
  Previous (v0): (empty)
  Current (v1): {guid}:192.168.x.x:...

[NetworkHelper] GetUnderlaySignature called
[NetworkHelper] Total interfaces found: X
  [BASE] Ethernet (...)          ✅
  [SKIP] RahVPN (Unknown, Up)    ✅ باید SKIP باشد
  [SKIP] Loopback (...)           ✅

[NetworkEpoch] IsCurrent check:
  Start version: 1
  Current version: 1              ✅ باید برابر باشند
  Result: True                    ✅
```

### انتظارات:
- [ ] اتصال stable می‌ماند (بدون disconnect)
- [ ] Network version ثابت است (مثلاً v1)
- [ ] Interface "RahVPN" به عنوان `[SKIP]` detect می‌شود، نه `[BASE]`
- [ ] هیچ False positive network change نیست

### در صورت مشکل (False Disconnect):
❌ اگر logs این را نشان می‌دهد:
```
[NetworkHelper] [BASE] RahVPN    ⚠️ WRONG!
[NetworkEpoch] Network signature changed:
  Previous (v1): ...
  Current (v2): ...               ⚠️ False positive
[NetworkEpoch] IsCurrent check:
  Result: False                   ⚠️ Causes disconnect
```

**→ کد NetworkEpoch.BaseAdapter() را بررسی کنید** - فیلتر TUN interface درست کار نمی‌کند

---

## تست 8: Reconnect سریع (Stability)

### مراحل:
1. [ ] Connect → Disconnect → Connect × 3 بار
2. [ ] هر بار منتظر اتصال کامل بمانید
3. [ ] logs را برای memory leak یا resource exhaustion بررسی کنید

### انتظارات:
- [ ] هر 3 بار موفقیت‌آمیز است
- [ ] هیچ port conflict (1819) رخ نمی‌دهد
- [ ] هیچ TUN interface conflict رخ نمی‌دهد
- [ ] Process cleanup صحیح است

---

## تست 9: بررسی Split-Tunnel Routing

### مراحل:
1. [ ] Connect با Mode 1
2. [ ] بررسی routing table:
```cmd
route print
# باید ببینید:
# - 0.0.0.0/0 → RahVPN interface (default route)
# - 198.18.0.0/16 → RahVPN (sing-box fake-ip range)
```

### انتظارات:
- [ ] Default route از طریق TUN است
- [ ] sing-box fake-ip range (198.18.0.0/16) روت شده
- [ ] (اختیاری) سایت‌های ایرانی bypass می‌شوند (در صورت فعال بودن routing profile)

---

## تست 10: Performance و Latency

### مراحل:
1. [ ] Connect با Mode 1
2. [ ] Speed test:
```cmd
# Windows PowerShell:
Measure-Command { Invoke-WebRequest -Uri "https://www.google.com" -UseBasicParsing }

# یا از fast.com / speedtest.net استفاده کنید
```

### انتظارات (تقریبی):
- [ ] Latency: 50-200ms (بسته به موقعیت جغرافیایی)
- [ ] Download speed: حداقل 5-10 Mbps
- [ ] Upload speed: حداقل 2-5 Mbps
- [ ] Packet loss: < 1%

---

## تست 11: خطا‌های شناخته‌شده و Error Codes

### تست RAH-E1001 (Engine Not Found):
1. [ ] engines folder را rename کنید
2. [ ] VPN-Engine-v8.exe را اجرا کنید
3. [ ] انتظار: خطای RAH-E1001 با پیام واضح

### تست RAH-E2001 (Aether Startup Failed):
1. [ ] aether.exe را delete کنید
2. [ ] تلاش برای اتصال
3. [ ] انتظار: خطای RAH-E2001

### تست RAH-E3001 (sing-box Startup Failed):
1. [ ] sing-box.exe را delete کنید
2. [ ] تلاش برای اتصال
3. [ ] انتظار: خطای RAH-E3001

### تست RAH-E2018 (All Fallbacks Failed):
1. [ ] در ایران: تلاش برای اتصال با Mode 4
2. [ ] انتظار: خطای RAH-E2018 با لیست fallback modes

---

## تست 12: بررسی Zero-Leak DNS

### مراحل:
1. [ ] Connect با هر mode
2. [ ] بررسی DNS leak:
   - [ ] `https://www.dnsleaktest.com`
   - [ ] `https://ipleak.net`

### انتظارات:
- [ ] تمام DNS queries از طریق 198.18.0.2 (sing-box) هستند
- [ ] هیچ system DNS leak نیست
- [ ] DNS servers نمایش داده شده: Cloudflare یا مربوط به WARP

---

## تست 13: خروج کامل برنامه

### مراحل:
1. [ ] در حالت متصل، File → Exit را انتخاب کنید
2. [ ] منتظر بمانید (2-5 ثانیه)

### انتظارات:
- [ ] اتصال قطع می‌شود
- [ ] تمام engine processes بسته می‌شوند
- [ ] TUN interface حذف می‌شود
- [ ] برنامه کاملاً exit می‌کند (در Task Manager نیست)

---

## خلاصه نتایج تست

| Test | Status | Notes |
|------|--------|-------|
| Engine Discovery | ⬜ Pass / ⬜ Fail | |
| Mode 1 (WireGuard) | ⬜ Pass / ⬜ Fail | |
| Mode 2 (MASQUE) | ⬜ Pass / ⬜ Fail | |
| Mode 3 (AutoSmart) | ⬜ Pass / ⬜ Fail | |
| Mode 4 (ForeignNat64) | ⬜ Pass / ⬜ Fail / ⬜ N/A | |
| Disconnect/Cleanup | ⬜ Pass / ⬜ Fail | |
| Network Stability | ⬜ Pass / ⬜ Fail | False positives? |
| Reconnect Stability | ⬜ Pass / ⬜ Fail | |
| Split-Tunnel Routing | ⬜ Pass / ⬜ Fail | |
| Performance | ⬜ Pass / ⬜ Fail | Speed: ___ Mbps |
| Error Handling | ⬜ Pass / ⬜ Fail | |
| DNS Leak Test | ⬜ Pass / ⬜ Fail | |
| Clean Exit | ⬜ Pass / ⬜ Fail | |

---

## گزارش مشکلات

اگر هر تستی fail شد:
1. ✅ DebugView logs را ذخیره کنید
2. ✅ Screenshot از error message
3. ✅ System info: Windows version, .NET version
4. ✅ شرح دقیق مراحل reproduce
5. ✅ ارسال به developer

---

**تاریخ تست**: __________  
**نسخه RahVPN**: v0.8.0-beta  
**تست شده توسط**: __________  
**محیط**: Windows ___ x64
