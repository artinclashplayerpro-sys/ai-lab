# ساخت نسخهٔ دسکتاپ (exe) — راهنمای Electron

بازی یک اپ وب است؛ برای exe واقعی، آن را در یک پوستهٔ Electron می‌پیچیم.
این مراحل را **روی سیستم خودتان** اجرا کنید (سندباکس نمی‌تواند فایل بزرگ تحویل دهد).
پیش‌نیاز: [Node.js LTS](https://nodejs.org) (نسخهٔ ۱۸ به بالا) + ویندوز ۱۰/۱۱.

## ۱. ساخت پروژهٔ پوسته

```bat
mkdir bedrock-desktop
cd bedrock-desktop
npm init -y
npm install --save-dev electron@latest electron-builder@latest
```

## ۲. فایل `main.js` (کنار package.json)

```js
const { app, BrowserWindow } = require('electron');

function createWindow () {
  const win = new BrowserWindow({
    width: 1280, height: 800,
    autoHideMenuBar: true,
    title: 'BEDROCK Playground',
    webPreferences: { contextIsolation: true }
  });
  win.loadFile('index.html');            // نسخهٔ آفلاین محلی
  // win.loadURL('https://cdn.jsdelivr.net/gh/artinclashplayerpro-sys/ai-lab@main/bedrock-playground/index.html');
}

app.whenReady().then(createWindow);
app.on('window-all-closed', () => app.quit());
```

## ۳. نسخهٔ آفلاین (اختیاری ولی پیشنهادی)

بازی Three.js را از CDN می‌گیرد؛ برای اجرای بدون اینترنت، همان فایل را محلی کنید:

```bat
curl -L -o three.module.js https://cdn.jsdelivr.net/npm/three@0.160.0/build/three.module.js
curl -L -o index.html https://cdn.jsdelivr.net/gh/artinclashplayerpro-sys/ai-lab@main/bedrock-playground/index.html
```

سپس در `index.html` فقط خط اول اسکریپت ماژول را عوض کنید (هر دو مسیر import را):

```js
// قبل:  THREE = await import('https://cdn.jsdelivr.net/npm/three@0.160.0/build/three.module.js');
// بعد:
THREE = await import('./three.module.js');
```

(بلوک try/catch دوم CDN را می‌توانید حذف کنید یا همین‌طور بگذارید — محلی اول موفق می‌شود.)

## ۴. `package.json` — این فیلدها را اضافه/اصلاح کنید

```json
{
  "main": "main.js",
  "scripts": {
    "start": "electron .",
    "dist": "electron-builder --win portable"
  },
  "build": {
    "appId": "ir.ailab.bedrock",
    "productName": "BEDROCK Playground",
    "files": [ "main.js", "index.html", "three.module.js" ],
    "win": { "target": "portable" }
  }
}
```

## ۵. اجرا و ساخت exe

```bat
npm start          :: اجرای آزمایشی در همان پنجرهٔ دسکتاپ
npm run dist       :: ساخت exe
```

خروجی در پوشهٔ `dist\`: **BEDROCK Playground 1.0.0.exe** (portable، حدود ۹۰ مگابایت —
روی هر ویندوز ۱۰/۱۱ بدون نصب اجرا می‌شود).

## نکته‌ها

- ذخیرهٔ دنیا (`K`/`L`) در Electron هم کار می‌کند (localStorage در پوشهٔ userData اپ ذخیره می‌شود).
- گیم‌پاد، pointer-lock موس و صدای رویه‌ای همه در Electron پشتیبانی می‌شوند.
- اگر آنتی‌ویروس روی portable exe هشدار داد، طبیعی است؛ می‌توانید در `build.win.target`
  به جای `portable` مقدار `nsis` بگذارید تا installer استاندارد بسازد.
- برای آیکون اختصاصی: فایل `icon.ico` را کنار main.js بگذارید و در build اضافه کنید
  `"icon": "icon.ico"`.
- بروزرسانی بازی: فقط `index.html` جدید را از مخزن بگیرید و جایگزین کنید (یا در حالت
  `loadURL` هیچ کاری لازم نیست — همیشه آخرین نسخهٔ main را اجرا می‌کند).
