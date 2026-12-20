<p align="center">
  <img src="docs/logo.png" width="96" height="96" alt="T0ptimizer Logo" />
</p>

<h1 align="center">T0ptimizer</h1>

<p align="center">
  <strong>Lightweight Windows 10 &amp; 11 Optimizer — from basic tweaks to advanced tuning.</strong><br/>
  <em>Ứng dụng tối ưu Windows 10 &amp; 11 gọn nhẹ — từ cơ bản đến nâng cao.</em>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-2563eb?style=flat-square&logo=windows" alt="Windows 10/11" />
  <img src="https://img.shields.io/badge/Framework-.NET%204.x-7c3aed?style=flat-square" alt=".NET Framework 4.x" />
  <img src="https://img.shields.io/badge/Languages-English%20%7C%20Ti%E1%BA%BFng%20Vi%E1%BB%87t-16a34a?style=flat-square" alt="Languages" />
  <img src="https://img.shields.io/badge/License-MIT-f59e0b?style=flat-square" alt="MIT License" />
</p>

---

## Screenshots

| Dark Mode (English) | Light Mode (English) |
| :---: | :---: |
| ![T0ptimizer Dark Mode](docs/screenshot-dark.png) | ![T0ptimizer Light Mode](docs/screenshot-light.png) |

<p align="center">
  <strong>Vietnamese Interface / Giao diện Tiếng Việt</strong><br/><br/>
  <img src="docs/screenshot-vi.png" width="80%" alt="T0ptimizer Vietnamese Dark Mode" />
</p>

---

## Features

- **No installation required** — single standalone `T0ptimizer.exe` (~140 KB) built with built-in Windows `.NET Framework 4.x` (`csc.exe`).
- **Dark & Light Themes** — instant toggle in the sidebar, remembered across sessions (defaults to your Windows app theme on first launch).
- **Bilingual UI (English & Tiếng Việt)** — defaults to **English**, with a one-click `English | Tiếng Việt` switcher in the sidebar.
- **59 Reversible Tweaks** — each tweak has a toggle switch and a plain-language explanation underneath, plus live status detection directly from Windows Registry and system services.
- **Smart Safety Labels** — `Recommended`, `Windows 11`, `Caution` (confirmation prompt), `Restart Explorer`, and `Restart required`.
- **Instant Search** — quickly filter tweaks across all categories (supports searching without Vietnamese accents too).
- **Built-in Cleanup & Repair Tools** — clear Temp files, empty Recycle Bin, clean Windows Update cache, flush DNS, reset network stack, run SFC, open Disk Cleanup, manage Startup apps, restart Explorer, and create a System Restore point.

### Categories

1. **Overview (`Tổng quan`)** — live system info (OS, build, CPU, RAM, disk, uptime, active tweaks count) and quick actions (Create restore point, Apply recommended, Revert all).
2. **Basic (`Cơ bản`)** — file extensions, hidden files, This PC launch, faster menus, disable Sticky Keys prompt, disable ads/promo installs, Windows Dark Mode, etc.
3. **Performance (`Hiệu năng`)** — High Performance power plan, Game Mode, disable Game DVR, HAGS, GPU/game scheduling, foreground priority, visual effects, background apps, startup delay, Power Throttling, mouse acceleration.
4. **Privacy (`Quyền riêng tư`)** — Telemetry, DiagTrack, Advertising ID, Activity History, Bing search in Start, tailored experiences, feedback prompts, Location, Copilot, Recall, online speech recognition.
5. **Network (`Mạng`)** — Network Throttling, Cloudflare DNS (`1.1.1.1`), Nagle's algorithm, P2P Delivery Optimization, QoS reserved bandwidth, LLMNR.
6. **Appearance (`Giao diện`)** — classic Windows 10 context menu, left-align taskbar, Task View, Widgets/News, taskbar search box, seconds in clock, transparency, Aero Shake, full path in Explorer, Explorer ads.
7. **Advanced (`Nâng cao`)** — SysMain, Windows Search indexing, Print Spooler, rarely used services, Hibernation, Fast Startup, exclude drivers from Windows Update, Error Reporting, automatic maintenance, NTFS last-access timestamps, Memory Integrity.
8. **Cleanup & Tools (`Dọn dẹp & Công cụ`)** — one-click cleanup and built-in Windows maintenance utilities.

---

## Download

1. Go to the **[Releases](../../releases)** page of this repository.
2. Download `T0ptimizer.exe` from the latest release.
3. Double-click to run (requires **Administrator** privileges to apply system tweaks).

> **Windows SmartScreen notice:** Because `T0ptimizer.exe` is an unsigned open-source binary, Windows SmartScreen may show a warning on first run. Click **More info → Run anyway** (or build it yourself from source below).

> **Safety tip:** Always create a **System Restore Point** from the **Overview** tab before enabling tweaks in the **Advanced** category.

---

## Build from Source

No Visual Studio or external SDK is required — Windows 10 and 11 already include the C# compiler (`csc.exe`).

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The compiled executable will be generated at:

```text
dist\T0ptimizer.exe
```

Optional flags:
- `-regenIcon` — regenerate `src\app.ico` and `docs\logo.png` from `src\make_icon.ps1`.
- `-test` — also compile `test\T0ptimizer_test.exe` (non-admin UI self-test binary).

---

## Tiếng Việt (Tóm tắt)

- **T0ptimizer** là công cụ tối ưu Windows 10/11 gọn nhẹ (file `.exe` duy nhất, không cần cài đặt).
- Hỗ trợ **giao diện Tối / Sáng** và **2 ngôn ngữ: English (mặc định) / Tiếng Việt** ngay ở thanh bên trái.
- Gồm **59 tweak** từ cơ bản đến nâng cao; mỗi tweak đều có **công tắc bật/tắt** và **giải thích ngắn gọn** ngay bên dưới.
- Tải bản chạy sẵn tại mục **[Releases](../../releases)**. Nên tạo **Điểm khôi phục hệ thống** ở trang *Tổng quan* trước khi tinh chỉnh mục *Nâng cao*.

---

## License

Licensed under the [MIT License](LICENSE).
