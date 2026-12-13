<p align="center">
  <img src="assets/logo-android.png" width="120" alt="RahVPN Android">
  &nbsp;&nbsp;&nbsp;
  <img src="assets/logo-windows.png" width="120" alt="RahVPN Windows">
</p>

<h1 align="center">RahVPN</h1>
<p align="center">VPN برای ویندوز و اندروید</p>

## دانلود
- [ویندوز 0.10.5](https://github.com/godplayerat-debug/RahVPN/releases/tag/windows-v0.10.5) — x64 و ARM64
- [اندروید 0.10.5](https://github.com/godplayerat-debug/RahVPN/releases/tag/android-v0.10.5) — arm64، armv7، x86_64، universal
- [همه نسخه‌ها](https://github.com/godplayerat-debug/RahVPN/releases)

## ساخته‌شده با
RahVPN این ابزارهای رایگان و متن‌باز را کنار هم می‌گذارد و بین آن‌ها خودکار جابه‌جا می‌شود. از سازندگانشان سپاسگزاریم:
- [Aether](https://github.com/CluvexStudio/Aether) — اتصال WARP، MASQUE و NAT64
- [Psiphon tunnel-core](https://github.com/Psiphon-Labs/psiphon-tunnel-core) — موتور Psiphon
- [sing-box](https://github.com/SagerNet/sing-box) — تونل و مسیریابی تفکیکی
- [hev-socks5-tunnel](https://github.com/heiher/hev-socks5-tunnel) — تونل در اندروید
- [Wintun](https://www.wintun.net/) — درایور تونل در ویندوز
- [Cloudflare WARP](https://one.one.one.one/) — شبکهٔ WARP

## کد منبع (Source code)
کل کد برنامه همین‌جاست، با مجوز [GPL-3.0](LICENSE):
- `src/app/` — برنامهٔ ویندوز (C# / WinForms، .NET Framework 4.8)
- `android/` — برنامهٔ اندروید (Kotlin)
- `linux/` — نسخهٔ لینوکس (اسکریپت)
- `worker/` — ورکر آمار ناشناس (Cloudflare Worker؛ بدون IP یا اطلاعات شخصی)
- `ci/workflows/` — ساخت و تست خودکار (GitHub Actions)

موتورهای جانبی (sing-box، Aether/Psiphon، Wintun) داخل مخزن نیستند و موقع ساخت از انتشار رسمی خودشان دانلود می‌شوند؛ جزئیات در [engines/README.md](engines/README.md).

### Build
- Windows: `dotnet build src/app/RahVPN.csproj -c Release`, then put the engine binaries listed in `engines/README.md` into an `engines` folder next to the exe.
- Android: `cd android && ./gradlew assembleRelease` (use your own keystore via `RAH_KEYSTORE`).

## سازندگان
- [godplayerat-debug](https://github.com/godplayerat-debug) — طراحی و توسعه
- Hark — همکار در توسعه، ساخت و تست
