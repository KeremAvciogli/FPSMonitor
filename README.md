<p align="center"><img src="docs/logo.png" width="96" alt="FPSMonitor logo"></p>

# FPSMonitor

A dead-simple in-game overlay: FPS, CPU and GPU usage/temperature, VRAM and RAM — in the corner you choose.
Think RivaTuner, without the 200 settings. Works on NVIDIA, AMD and Intel.
Available in English, Türkçe, Deutsch, Español, Français, Italiano, Português, Русский, 中文 and 日本語.

**İndir / Download:** [FPSMonitor-Setup (latest release)](../../releases/latest) — Windows 10/11, 64-bit

FPSMonitor, fpsmon.com ile ilişkili değildir. / FPSMonitor is not affiliated with fpsmon.com.

```
GPU   97%  71°C
VRAM  18.2 / 24.0 GB
CPU   34%  62°C
RAM   14.1 / 64.0 GB
FPS   144  6.9 ms
```

## Kullanım (TR)
1. [Releases](../../releases/latest) sayfasından `FPSMonitor-Setup-x.y.z.exe`'yi indir, çalıştır ve kur. Masaüstüne ve Başlat menüsüne kısayol eklenir. Başka bir şey (.NET vb.) kurman gerekmez; CPU sıcaklığı için gereken PawnIO sürücüsü de otomatik kurulur (internet gerekir). Uygulama yönetici izni ister (FPS ölçümü için gerekli).
2. Oyunu aç (tam ekran ya da pencereli): overlay kendiliğinden görünür. Varsayılan kısayol **Ctrl+Shift+O** ile istediğin an aç/kapa; kısayol ayarlardan değiştirilebilir (**Göster / gizle kısayolu** kutusuna tıklayıp yeni kombinasyona bas).
3. Açılan pencereden ayarla (kapatınca tepside çalışmaya devam eder; geri açmak için tepsi simgesine çift tıkla):
   - **Ekranda nerede dursun?** Hazır köşelerden birini seç ya da **Sürükleyerek taşı**'ya basıp penceredeki küçük ekranda göstergeyi sürükle (overlay ekrandaysa o da anında birlikte kayar). **Kenarda küçük boşluk bırak** seçeneğiyle ekran kenarına yapışık ya da biraz içeride durabilir.
   - **Neler görünsün?** Hangi değerlerin görüneceği.
   - **Mod**: *Standart* (sade) veya *Gelişmiş* → "Sensörleri seç…" ile CPU, GPU ve RAM sensörlerinden (çekirdek başına sıcaklık, MHz, Watt, yük vb.) istediğini ekleyebilirsin.
   - **Dil**: sağ üstteki listeden seç (10 dil). İlk açılışta Windows'un dili kullanılır.
   - **Ne zaman görünsün?** *Oyun açıkken* (varsayılan), *Hep göster* ya da *Gösterme*; aynı anda yalnızca biri seçili olabilir.
   - **Windows açılınca arka planda başlat**: bilgisayar açılınca tepside sessizce başlar (UAC sormaz).
   - **Yazı boyutu**: overlay yazısını büyütüp küçült.
   - **Arka plan** ve **Yazı rengi** (alt satır): overlay'in arka plan saydamlığını (%0-100) ve rengini seç (Renkli, Beyaz, Sarı, Yeşil, Camgöbeği, Kırmızı).

**CPU sıcaklığı "—" mi görünüyor?** CPU sıcaklığı (Intel ve AMD) PawnIO sürücüsü gerektirir. Kurulum sırasında internet yoksa penceredeki **PawnIO'yu kur** butonuna bas; yeniden başlatmaya gerek yok. Elle kurmak istersen: `winget install namazso.PawnIO -e`

## Usage (EN)
Download `FPSMonitor-Setup-x.y.z.exe` from [Releases](../../releases/latest) and run it (adds desktop and Start menu shortcuts, also installs the PawnIO driver needed for CPU temperature; nothing else such as .NET is needed; uninstall from Windows Settings). The app needs admin for FPS capture. Start a game and the overlay appears; the default hotkey **Ctrl+Shift+O** toggles it any time and can be changed in the settings (click the shortcut box and press a new combination). Settings live in the app window (closing it keeps FPSMonitor in the tray; double-click the tray icon to reopen): position (pick a preset, or press "Sürükleyerek taşı" and drag the preview on the mini screen; the real overlay follows live if it is showing; optional gap from the screen edge), language (10 languages, picked from Windows on first run), when to show it (while a game runs, always, or never), metrics, overlay background opacity and text color, Standard/Advanced mode (Advanced lets you add any CPU, GPU or RAM sensor: per-core temps, clocks, power, load). Tick "start with Windows" to launch it silently at logon (a scheduled task, no UAC prompt). Start with `--tray` to skip the window.
CPU temperature (Intel and AMD) needs the PawnIO driver: the installer installs it automatically (needs internet), or press "PawnIO'yu kur" in the window, or run `winget install namazso.PawnIO -e`. CPU usage and RAM are read directly from Windows and work on any CPU.

## Limitations
- Old **exclusive fullscreen** games (some DX9 titles) may draw over the overlay. Borderless/windowed and most modern fullscreen games work.
- FPS is captured with Microsoft ETW via PresentMon. Nothing is injected into the game, so the app is anti-cheat safe. PawnIO is a signed kernel driver; very strict anti-cheats may still react to drivers.
- A game is any app in front that keeps drawing (10+ FPS) and is not a known desktop app (browsers, Discord, Steam, Office, editors...). An unlisted app that animates constantly may be treated as a game.
- The exe is not code-signed, so Windows SmartScreen may warn on first run ("More info" → "Run anyway").

## Sorun bildirme / Reporting problems
Bir hata olursa ayrıntılar `%APPDATA%\FPSMonitor\error.log` dosyasına yazılır; bu dosyayı gönder (Win+R → `%APPDATA%\FPSMonitor`).
Errors are written to `%APPDATA%\FPSMonitor\error.log`; send that file.

## Sürüm notları / Changelog

### 1.4.0
- Yeni görünüm ayarları: **Arka plan** saydamlığı (%0-100) ve **Yazı rengi** (Renkli, Beyaz, Sarı, Yeşil, Camgöbeği, Kırmızı). Overlay'e ve önizlemeye anında yansır.
- Alt satır sadeleşti: açıklama yazısı ve Hata kaydını aç butonu kaldırıldı, sağda yalnızca sürüm numarası duruyor. Hata kaydı yine `%APPDATA%\FPSMonitor\error.log` dosyasına yazılıyor.

### 1.3.0
- Dil seçimi: English, Türkçe, Deutsch, Español, Français, Italiano, Português, Русский, 中文, 日本語. Sağ üstteki listeden seçilir; ilk açılışta Windows'un dili kullanılır.
- Dil değiştirince pencere, tepsi menüsü ve sensör penceresi anında değişir; yeniden başlatmak gerekmez.
- Kurulum da Windows diline göre 9 dilde açılır (Çince için İngilizce).
- Kısayol meşgulken gösterilen uyarı artık var olmayan butonu değil tepsi menüsünü gösteriyor.

### 1.2.0
- Yeni **Ne zaman görünsün?** seçimi: *Oyun açıkken*, *Hep göster* ya da *Gösterme*. Aynı anda yalnızca biri seçili olabilir; eski "Oyun yokken de göster" kutusunun yerini aldı.
- Penceredeki "Overlay'i göster / gizle" butonu kaldırıldı (Ctrl+Shift+O kısayolu ve tepsi menüsü duruyor).
- Kurulum PawnIO sürücüsünü artık sormadan, her zaman kuruyor; CPU sıcaklığı kurulumdan hemen sonra çalışır.

### 1.1.0
- Veriler çok daha anlık: overlay saniyede 4 kez yenileniyor, FPS son yarım saniyeye göre hesaplanıyor, sensörler yarım saniyede bir okunuyor.
- Gecikmeler ve takılmalar giderildi: sensörler artık arka planda okunuyor (her okuma ~100 ms sürüp pencereyi kilitliyordu). Sadece gösterilen ekran kartı okunduğu için işlemci yükü artmadı.
- Tüm ayar değişiklikleri (göstergeler, konum, mod, yazı boyutu) overlay'e ve penceredeki önizlemeye anında yansıyor. Yazı boyutu kaydırıcısının geç değişme hatası düzeltildi.
- Sürükleyerek taşı butonuna basınca göstergeyi penceredeki küçük ekranda sürükleyebiliyorsun; overlay ekrandaysa o da anında birlikte kayıyor, kapalıysa kapalı kalıyor. Gerçek ekranda sürükleme kaldırıldı.
- Yeni seçenek: Kenarda küçük boşluk bırak (açıkken overlay ekran kenarına yapışmaz, kapatınca tam kenarda durur).
- Uzun süre açık kalınca biriken küçük kaynak sızıntıları giderildi.

### 1.0.1
- CPU kullanımı bazı sistemlerde (özellikle AMD) 0'da kalıyordu: artık doğrudan Windows'tan okunuyor, her işlemcide çalışır. RAM de Windows'tan okunuyor.
- AMD Ryzen, AMD Radeon ve Intel Arc için ek sensör desteği: sıcaklık ve VRAM daha fazla sistemde görünür.
- Kurulum, CPU sıcaklığı için PawnIO sürücüsünü de kurabiliyor (varsayılan olarak işaretli).
- Pencerede Çıkış butonu kaldırıldı; kapatmak için tepsi simgesine sağ tıkla, Çıkış'ı seç.

### 1.0.0
- İlk sürüm: FPS, kare süresi, CPU/GPU kullanımı ve sıcaklığı, VRAM, RAM.
- Oyun açılınca otomatik görünme (tam ekran ve pencereli), Ctrl+Shift+O kısayolu.
- Konum seçici (küçük ekran, hazır köşeler, sürükle-bırak), Standart ve Gelişmiş mod.
- Windows ile başlatma, yazı boyutu, hata kaydı, kurulum dosyası.

## Build
Requires the .NET 10 SDK and [Inno Setup 6](https://jrsoftware.org/isdl.php).
```
powershell -ExecutionPolicy Bypass -File build.ps1
```
Runs the tests and builds `dist/FPSMonitor-Setup-<version>.exe` (version from `src/FPSMonitor/FPSMonitor.csproj`).

The tests also draw every window in all 10 languages to `tests/FPSMonitor.Tests/bin/Debug/net10.0-windows/screenshots/`
and fail if the settings window is taller than a 768p screen or a label is cut off.
Add `-SelfTest` to run `FPSMonitor.exe --selftest` after publishing (asks for admin): it checks PresentMon, sensors,
the hotkey, the startup task and the settings file, and writes `%APPDATA%\FPSMonitor\selftest.txt`.

### Yayın öncesi elle kontrol / Manual check before a release
These need a real screen and a clean PC, so they are not automated:
- [ ] Overlay appears by itself on top of a real game, windowed and fullscreen, with plausible FPS; the hotkey (default `Ctrl+Shift+O`) hides and shows it, and a new one picked in the settings works at once.
- [ ] Installer on a clean PC (no PawnIO): setup downloads and installs PawnIO, then CPU temperature shows a value.
- [ ] Kill `FPSMonitor.exe` in Task Manager (End task): `PresentMon.exe` disappears from the process list too.
- [ ] Desktop shortcut starts the app after one UAC prompt; "Start with Windows" brings it to the tray after a restart.

## License
MIT. Bundles PresentMon (MIT) and LibreHardwareMonitorLib (MPL-2.0); see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
