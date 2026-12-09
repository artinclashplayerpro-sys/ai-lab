# تاریخچه تغییرات راه

## نسخه 0.8.0-beta (Standalone) - به‌روزرسانی 2026-12-09

### 🔍 افزودن Debug Logging جامع

#### هدف
برای troubleshooting مشکلات engine discovery، network detection، و اتصال، **Debug logging جامع** به تمام کامپوننت‌های کلیدی اضافه شده است.

#### کامپوننت‌های لاگ شده
- **WintunHelper.cs**: مسیر engines، وجود wintun.dll، اندازه فایل
- **EngineOrchestrator.cs**: تمام مراحل ConnectAsync/Disconnect، fallback chain
- **EngineBase.cs**: Process startup، PID، arguments، exit codes
- **AetherEngine.cs**: Protocol mode mapping، SOCKS5 handshake
- **SingBoxEngine.cs**: Config generation، TUN interface status، DNS tests
- **NetworkHelper.cs**: Interface enumeration، BASE/SKIP filtering
- **NetworkEpoch.cs**: Network signature changes، version tracking

#### نحوه استفاده
1. دانلود و اجرای **DebugView** (Sysinternals) به عنوان Administrator
2. فعال کردن `Capture Win32` و `Capture Global Win32`
3. اجرای VPN-Engine-v8.exe
4. مشاهده تمام logs با prefix: `[EngineOrchestrator]`، `[Aether]`، `[sing-box]`، etc.

#### مستندات
- **DEBUG-LOGGING-GUIDE.md**: راهنمای کامل capture و تفسیر logs
- **TESTING-CHECKLIST.md**: چک‌لیست تست عملکردی با انتظارات log

---

## نسخه 0.8.0-beta (Standalone) - 2026-12-08

### تغییرات اساسی معماری

#### 🚀 جایگزینی کامل موتور
- **حذف وابستگی به Cloudflare WARP Client**
  - دیگر نیازی به نصب `Install-WARP.cmd` نیست
  - تمام موتورها داخل بسته Standalone
  
- **معماری دولایه جدید:**
  - **Aether v2.4.0**: پروکسی SOCKS5 با سه حالت (gool/mim/gool-classic)
  - **sing-box v1.14.7**: TUN interface + routing + DNS management
  - **Wintun v0.14.1**: درایور شبکه مجازی با کارایی بالا

#### 📦 Portable و قابل‌حمل
- همه فایل‌های اجرایی در یک ZIP
- نیازی به Registry یا نصب سیستم‌سطح ندارد
- قابل اجرا از هر مسیر (USB، شبکه، Desktop)

### ویژگی‌های جدید

#### 🌐 NAT64 Fallback Chain
- حالت "وارپ به خارج" اکنون با زنجیره سه‌مرحله‌ای:
  1. gool (WireGuard) → اولین تلاش
  2. mim (MASQUE) → تلاش دوم
  3. gool-classic (پایدار) → تلاش نهایی
- تأخیر 2 ثانیه‌ای بین تلاش‌ها
- پیام خطای جامع در صورت شکست تمام روش‌ها

#### 🔧 Split Tunnel پیشرفته
- **پشتیبانی از Domain-based routing:**
  - قوانین `domain_suffix` برای مسیریابی سطح DNS
  - فهرست دامنه‌های ایرانی پیش‌فرض (.ir و خدمات داخلی)
- **پشتیبانی از Process-based routing:**
  - قوانین `process_name` برای برنامه‌های خاص (.exe)
- **IP/CIDR routing:**
  - قوانین CIDR برای شبکه‌های خاص
- **محدودیت:** تغییر قوانین نیاز به reconnect دارد (live sync غیرفعال)

#### 🔒 DNS بدون نشت
- مدیریت کامل DNS در سطح TUN توسط sing-box
- سرور اصلی: `1.1.1.1` (Cloudflare)
- سرور پشتیبان: `8.8.8.8` (Google)
- تمام queries از داخل tunnel (zero-leak)

#### 🛡️ کدهای خطای جدید
- **RAH-E1007**: Aether engine خطا در شروع
- **RAH-E1008**: sing-box engine خطا در شروع
- **RAH-E1009**: Wintun driver در دسترس نیست
- **RAH-E2017**: sing-box TUN health check شکست
- **RAH-E2018**: تمام روش‌های fallback ناموفق (Mode 4)

### بهبودها

#### ⚡ عملکرد
- کاهش latency با معماری دولایه
- مدیریت بهتر منابع سیستم
- Dispose pattern صحیح برای cleanup

#### 🧹 کد تمیزتر
- حذف کامل WindowsWarp و WarpSession
- کلاس‌های جدید: EngineOrchestrator، EngineBase، ConnectionResult
- NetworkHelper برای عملیات شبکه
- SingBoxConfigBuilder با fluent API

### تغییرات رابط کاربری

#### 📝 پیام‌های فارسی بهتر
- پیام‌های خطا واضح‌تر و راهنماتر
- اطلاع‌رسانی reconnect برای تغییر routing
- نمایش وضعیت engine در حالت Test

### تغییرات داخلی

#### 🔨 ساختار پروژه
- کلاس‌های جدید:
  - `WintunHelper.cs`: مدیریت Wintun driver
  - `EngineBase.cs`: کلاس پایه برای lifecycle
  - `AetherEngine.cs`: wrapper برای Aether
  - `SingBoxEngine.cs`: wrapper برای sing-box
  - `SingBoxConfigBuilder.cs`: تولید JSON config
  - `EngineOrchestrator.cs`: هماهنگی دولایه + fallback
  - `NetworkHelper.cs`: عملیات شبکه (جایگزین WindowsWarp statics)
  - `ConnectionResult.cs`: encapsulation نتیجه اتصال

#### 🗑️ حذف شده
- WindowsWarp instantiation (تمام references)
- WarpSession instantiation (تمام references)
- SyncSplitTunnelWithCli() (dead code)
- وابستگی به WARP CLI

#### ♻️ Refactoring های اصلی
- `Home.cs` constructor: EngineOrchestrator initialization
- `Home.cs` Run() method: connection handler با ConnectionResult
- `Home.cs` ApplyRoutingRulesLiveAsync(): ساده‌سازی (reconnect required)
- همه disconnect handlers: از EngineOrchestrator.DisconnectAsync()
- reset_split_tunnel: حذف WARP CLI calls

### Breaking Changes

⚠️ **توجه:** این نسخه با نسخه‌های قبلی سازگار نیست:

1. **نصب WARP لازم نیست:**
   - فایل `Install-WARP.cmd` دیگر کاربرد ندارد
   - اگر WARP قبلاً نصب کرده‌اید، می‌توانید آن را uninstall کنید

2. **تغییر قوانین مسیریابی:**
   - دیگر live sync انجام نمی‌شود
   - پس از تغییر قوانین، باید اتصال را قطع و وصل کنید

3. **تغییر مسیر فایل‌ها:**
   - موتورها در کنار RahVPN.exe قرار دارند
   - فایل config باید `aether.exe` و `sing-box.exe` را پیدا کند

### ارتقا از 0.7.2-beta

1. اتصال را در نسخه قبلی قطع کنید
2. بسته 0.8.0-beta را در پوشه جدید استخراج کنید
3. فایل `RahVPN.exe.config` قدیمی را کپی کنید (اختیاری)
4. RahVPN.exe را اجرا و شرایط را تأیید کنید
5. درایور Wintun نصب می‌شود (نیاز به Admin)
6. پس از نصب موفق، اتصال خودکار برقرار می‌شود

### مشکلات شناخته‌شده

- sing-box گاهی 2-3 ثانیه برای startup نیاز دارد
- در برخی شبکه‌ها، Mode 4 ممکن است با تأخیر بیشتر روبرو شود
- تغییر routing rules نیاز به reconnect دارد (نمی‌تواند live باشد)

### پشتیبانی

- کانال تلگرام: https://t.me/rahvpnconnect
- صفحه انتشارها: https://github.com/rahvpn/releases
- مستندات فنی: `TECHNICAL-fa.md`

---

## نسخه 0.7.2-beta - قبلی

نسخه قبلی با Cloudflare WARP Client. تاریخچه کامل در آرشیو موجود است.
