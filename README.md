# Koinot laboratoriyasi

Koinot laboratoriyasi — sayyoralar va kosmik hodisalarni interaktiv 3D ko‘rinishda o‘rganish uchun Windows desktop ilovasi. Ilova Kepler orbitalari, sayyora xususiyatlari va kosmik jismlarning to‘qnashuv fizikasi asosida tajribalar o‘tkazish imkonini beradi.

## Imkoniyatlar

- Sayyoralar va Koinot sahnalari o‘rtasida almashish.
- Sayyoralar haqida radius, massa, tortishish, qochish tezligi, sutka va yil davomiyligi kabi ma’lumotlarni ko‘rish.
- Tosh va pichoq bilan sayyora yuzasida tajriba o‘tkazish, sayyorani tiklash.
- To‘qnashuv energiyasi, urilish tezligi va krater o‘lchamini hisoblash; energiya sayyorani parchalash uchun yetarli bo‘lsa, natijani ko‘rsatish.
- 3D grafikani brauzer komponenti orqali desktop oynada ko‘rsatish.

## Ishga tushirish

Windows x64 kompyuterida tayyor ilovani `Koinot laboratoriyasi Setup.exe` orqali o‘rnating. O‘rnatuvchi Microsoft Edge WebView2 Runtime mavjudligini tekshiradi; runtime bo‘lmasa, uni Microsoft serveridan yuklab o‘rnatish uchun internet kerak bo‘ladi.

Ilovani manba kodidan Windows PowerShell yordamida yaratish:

```powershell
.\build.ps1
```

Skript `Koinot laboratoriyasi.exe` va `Koinot laboratoriyasi Setup.exe` fayllarini yaratadi. WebView2 kutubxonalari va Microsoft tomonidan imzolangan Runtime bootstrapperi `Dependencies/WebView2/` ichida bo‘lishi kerak.

## Loyiha tuzilishi

- `Koinot laboratoriyasi.html` — interaktiv 3D tajribalar va brauzer interfeysi.
- `KoinotApp.cs`, `AppSupport.cs` — Windows desktop ilovasi va uning yordamchi funksiyalari.
- `KoinotSetup.cs` — Windows o‘rnatuvchisi.
- `build.ps1` — ilova va o‘rnatuvchini yaratish skripti.
- `three.min.js`, `logo.png`, `Koinot.ico` — grafik kutubxona va loyiha tasvirlari.
- `Dependencies/WebView2/` — WebView2 kutubxonalari, litsenziya va Runtime o‘rnatuvchisi.

## Litsenziya

WebView2 uchun litsenziya `Dependencies/WebView2/LICENSE.txt` faylida keltirilgan. Boshqa loyiha fayllari uchun alohida litsenziya belgilanmagan.