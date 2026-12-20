<p align="center">
  <img src="source/launcher/assets/garuda-launcher-logo.png" alt="Garuda Launcher" width="420">
</p>

<h1 align="center">Garuda Launcher</h1>

[English](#english) · [Bahasa Indonesia](#bahasa-indonesia)

## English

Garuda Launcher runs **garuda.exe**, a GPL-3.0 Windows compatibility engine based on VODKA's larp code with Garuda patches. The launcher also draws on AMER and Whiskey. Use your own legally obtained copy of the Xbox Series game build 1.0.2.1.

### Install and play

**-win64.zip** is the Windows package used for both installation and automatic updates. It contains the launcher, Windows x64 engine, artwork, optional mods and the Indonesian subtitle pack.

1. For a new installation, download **Garuda-Launcher-0.0.7-win64.zip** from [GitHub Releases](https://github.com/hmei7-id/garuda-launcher/releases/latest). Extract it to a writable folder on an SSD, such as **D:\Garuda-Launcher**.
2. Start **Garuda-Launcher.exe**. If the game is not found automatically, open **Settings → Game & Paths** and select the folder containing **game_scarlett_master.exe**.
3. On the first run, **Auto Setting** checks your hardware and applies the recommended profile. On later runs, apply a new profile manually from the same tab.
4. Open **Runtimes** to install the components your chosen upscaler or Frame Generation mode needs. Follow each package's progress. If an install fails, open **Console** for details or choose **Retry**.
5. Choose **Prepare Shaders** to build the shader cache before playing, or let the engine prepare it on the first launch. The first pass can take 15–25 minutes. Keep **garuda_engine\cache** for subsequent launches.
6. Choose **Play Now**, or press **Triangle** on PlayStation or **Y** on Xbox.

| Component | Minimum | Recommended |
|---|---|---|
| OS | Windows 10 22H2 x64 | Windows 11 23H2 or later |
| CPU | x86-64-v3 with AVX2, FMA and BMI2 | 12th-gen Intel or newer, or Ryzen 5000 or newer |
| RAM | 16 GB | 32 GB for full pipeline preparation |
| GPU | DirectX 12 Ultimate with Shader Model 6.6, mesh shaders and ray tracing | RTX 30/40/50 class with 8 GB or more |
| VRAM | 6 GB | 8 GB for Series S, 12 GB or more for Series X |
| Storage | 30 GB free for shader cache | NVMe SSD with at least 50 GB free |

### Language and controllers

- The GitHub release opens in **English** on a new profile. Use the launcher's language selector to switch to **Bahasa Indonesia**. The launcher remembers your selection.
- **Indonesian game translation is off by default.** In **Home → Subtitle Language**, select **Indonesian (Bahasa Indonesia)** to translate subtitles, dialogue, missions, HUD and game menus. This uses the included **id-ID.lpack** from [cekcokGG](https://github.com/jati251/cekcokGG) and takes effect on the next game launch. The launcher language and game translation are independent.
- **DualShock 4 (PS4)** is detected automatically over USB or Bluetooth, including when connected while the launcher is open. For Bluetooth, hold **Share + PS** until the light bar flashes and pair **Wireless Controller** in Windows. In **Auto** control mode, the launcher shows PlayStation button symbols when the DualShock 4 is active. If an Xbox controller is also connected, use either controller to take over launcher navigation. Use **L1/R1** to change tabs and **Cross** to select.

### Graphics, mods and saves

| Feature | How to use it |
|---|---|
| Auto Setting | Reviews CPU, GPU, RAM, display, Windows settings and storage. Also checks shader cache limits, compatibility settings, GPU selection, HAGS and geometry chunk overrides. |
| Console profiles | Start with Series S on 6–8 GB cards. Series X targets 12 GB or more. PS5 Pro targets high-end cards with 16 GB or more. |
| Upscaling and Frame Generation | Install DLSS, FSR or XeSS components from **Runtimes**. For an RTX 30-series card with 8 GB, start with Series S, 720p to 1080p DLSS Quality and a 30 FPS cap. XeSS FG 2x can raise the displayed frame rate. DLSS Frame Generation requires HAGS. |
| Owned DLC | Use **Settings → Advanced → Add-ons You Own** for content you own. |
| Garuda Mod | Disabled on fresh installs. Enable **GarudaMod.asi** in **Mods**, then press **F4** in offline story mode. The menu defaults to English and has its own language selector. ViceHook remains enabled. |
| Saves and diagnostics | Use **Save Games** for backup, restore, import and export. For bug reports, include console logs and the output of **Garuda-Launcher.exe --autotune**. |

The previous RTX 3060 8 GB benchmark averaged **27.2–29.4 base FPS** in the first Series S test with the settings above, **20.9–23.2** with Ray Reconstruction and **16.9–19.2** with PS5 Pro. The route used an i7-12700F, 32 GB of RAM and a 1080p display. See the [Indonesian benchmark tables](#hasil-uji-performa-rtx-3060-8-gb) for individual runs and frame times.

### Music Apps

In **Mods → Music Apps**, choose **All (Spotify + Apple + YT Music)** (default on new installs), **Spotify**, **Apple Music**, **YouTube Music**, or **Off**. When **All** is selected, all three apps appear together on the 3D in-game phone and share a single **F8** picker menu (**Garuda Music Hub**) so they never collide with each other. You can also select which service owns the in-car custom radio station under **Car Radio Station (Combined Mode)**.

- **3D In-Game Phone**: Spotify, Apple Music, and YT Music each register their own tile on the phone home grid.
- **Unified F8 Menu (Zero F8 Collision)**: With the phone closed, press **F8** to open the 3-player **Garuda Music Hub** (`1. Spotify`, `2. Apple Music`, `3. YouTube Music`), or jump directly using **Ctrl+F1** (Spotify), **Ctrl+F2** / **L1 + R1 + D-pad Up** (Apple Music), or **Ctrl+F3** (YouTube Music).
- **Spotify**: Open Spotify for Windows and sign in. Dismiss the sign-in guide with **F1** or **R3** (freeing `F6`).
- **Apple Music**: Open Apple Music for Windows, set its interface to English, expand the sidebar, and sign in.
- **YouTube Music**: Open [Pear Desktop](https://github.com/pear-devs/pear-desktop/releases) (YouTube Music desktop app) and play/queue a track.

Credits go to [LimPack's Spotify App Mod](https://github.com/LimPack1/Spotify-app-mod-GTVI), [maddenaims' Apple Music VI](https://github.com/maddenaims/Apple-Music-VI), YouTube Music for Darner (`1.1.2`), [letilav0's VISE](https://github.com/letilav0/VISE), c4k3ss' `vi_radio`, and [0x000NULL's ViceHook](https://github.com/0x000NULL/vicehook).

### Cache Folder (SSD Required), Engine Switcher (Garuda / LARP) & Fast Incremental Shader Precompile

- **Engine Selector (Garuda Engine vs LARP More Better)**: Switch between the bundled **Garuda Engine (`garuda.exe`)** and **LARP More Better (`larp.exe`)** directly from **Home** or **Settings → Game & Paths** (includes one-click SHA-256-verified installation of LARP More Better `v0.7.0-hotfix2` from [git.gtahub.st/larp-more-better](https://git.gtahub.st/larp-more-better/larp-more-better/releases), or browsing any existing `larp.exe`). Each engine automatically detects and keeps its own shader cache separate so Garuda and LARP caches never collide.

- **Custom Cache Folder & HDD→SSD Detection**: Open **Settings → Game & Paths → Shader Cache Folder** to choose any folder for `garuda_engine/cache`. The launcher detects HDD vs SSD (NVMe/SATA) automatically without admin rights, alerts you on **Home** and **Auto Setting** if your cache is on an HDD, and offers one-click switching to an SSD.
- **Auto CPU Detection & Incremental Precompile**: Clicking **Prepare Shaders** automatically detects your CPU cores/threads, RAM, and GPU vendor to choose the fastest safe `--jobs` worker count, checks which shaders are already compiled on disk, **compiles only the missing shaders**, and shows a live animated loading card with progress percentage and cached vs newly compiled counts.
- **Changing Resolution Does Not Require Recompiling Shaders**: Shader translations (`cache/shaders/`) do not depend on output resolution or upscaler scale, so switching between 720p, 1080p, 1440p, or 4K does not recompile shaders.

### Updates and data

The launcher checks [GitHub Releases](https://github.com/hmei7-id/garuda-launcher/releases/latest) when it opens. An available update appears on **Home**. The updater downloads **-win64.zip**, verifies the signature and package hash, and replaces only files that need updating. The launcher shows the changelog once on restart. Open **Tools & Saves → Launcher Update** to check manually, manage update preferences or roll back.

#### Tutorial: Updating from v0.0.3 – v0.0.6 to v0.0.7 WITHOUT recompiling shaders

Your shader cache from **v0.0.3 through v0.0.6** is **100% compatible** with **v0.0.7** (`garuda.exe`, `garuda-adl.exe`, `garuda-generic.exe`, and `shader-replace/` are byte-for-byte identical, and `garuda_engine/cache/` is never included in the release ZIP).

1. **Automatic update (Recommended):** Close the game, open your existing **Garuda-Launcher.exe**, and click **Home → Check for Updates** (or **Tools & Saves → Launcher Update → Update Now**). Your `garuda_engine/cache/`, CPU engine build, saves, and settings stay intact with **0 shader recompile**.
2. **Manual overwrite (`Garuda-Launcher-0.0.7-win64.zip` over v0.0.3):**
   - Close both the game and **Garuda-Launcher.exe**.
   - **Do NOT delete** `Garuda-Launcher\garuda_engine\cache`.
   - Extract `Garuda-Launcher-0.0.7-win64.zip` over your existing `Garuda-Launcher` folder and choose **Replace all** when prompted.
   - Start **Garuda-Launcher.exe**. If you previously installed the Alder Lake+ CPU build (`garuda-adl.exe`) in Auto Setting, verify it in **Auto Setting** so the exact warm pipeline manifest is reused.
3. **Moving an existing cache from HDD to SSD without recompiling:** First **copy** your existing `garuda_engine\cache` folder onto your SSD (e.g. `F:\GarudaCache`), then select that SSD folder in **Settings → Game & Paths → Choose Cache Folder**. All compiled shaders are immediately detected and reused.

| Data | Location |
|---|---|
| GitHub launcher settings, runtimes and logs | **%LOCALAPPDATA%\GarudaLauncher** |
| Game saves | **%LOCALAPPDATA%\GarudaLauncher\data** |
| Save backups | **%LOCALAPPDATA%\GarudaLauncher\save-backups** |
| Shader cache | **Garuda-Launcher\garuda_engine\cache** |
| Garuda Mod settings | **garuda_engine\bin\mods\GarudaMod\settings.ini** |

The GitHub build uses **%LOCALAPPDATA%\GarudaLauncher**. The developer build uses **%LOCALAPPDATA%\garuda**. Updates retain your saved language, subtitle preference, controls, saves, shader cache and mod configuration.

### Build from source

The repository contains the [C# launcher](source/launcher/), [Rust engine source archive](source/engine/), [optional weather-fix source](source/weather-fix/) and [release packaging script](tools/make-release.ps1). The playable package is available through GitHub Releases.

Run these commands from the repository root on Windows. The launcher uses the 64-bit .NET Framework 4.x C# compiler.

```powershell
New-Item -ItemType Directory -Force .\release\Garuda-Launcher | Out-Null
.\source\launcher\build-launcher.ps1 -Define GARUDA_RELEASE -Out "$PWD\release\Garuda-Launcher\Garuda-Launcher.exe"
```

Use the Rust and Windows SDK instructions under [Build dari source](#build-dari-source) to rebuild the engine. To verify a launcher build, run it with **--check** and **--print-command**.

### Troubleshooting

| Symptom | What to check |
|---|---|
| DualShock 4 does not appear | Check that Windows shows the controller, then reconnect the USB data cable or pair it again. If a remapper hides the controller, allow Windows to expose the native controller to the launcher. |
| Stutters entering new areas | Check **Auto Setting**, the NVIDIA shader cache size and pipeline preparation mode. Keep the existing shader cache. |
| DLSS Frame Generation is missing | Enable HAGS in Windows graphics settings and restart Windows. XeSS FG is also available for suitable RTX 20/30 cards. |
| VRAM is full or FPS drops | Select Series S, turn off Ray Reconstruction or reduce texture detail. |
| The F4 menu does not open | Check **garuda_engine\bin\mods\ViceHook.log** and confirm only one copy of each mod loader file is installed. |

### Changelog, credits and license

**0.0.6** adds progress bars for runtime installations and launcher updates, with a retry button for failed runtime installs. See [CHANGELOG.md](CHANGELOG.md) for the release history.

Garuda Launcher and the engine are distributed under [GNU GPL v3.0](LICENSE).

- **VODKA by skuza** provides the direct engine base. The bundled Garuda engine is built from the [source archive](source/engine/). Follow new upstream releases on [VODKA Releases](https://github.com/skuza-oss/vodka/releases/latest).
- **AMER by Moriz Brasco** contributed launcher design and the engine launch integration. [AMER](https://github.com/MorizBrasco/amer)
- **Whiskey by frizzynero** is a reference for the launcher interface. [Whiskey attribution in VODKA](https://github.com/skuza-oss/vodka#credits)
- **larp and its contributors** provide the upstream compatibility layer. [LarpCity / larp](https://github.com/larpcity/larp/)

Additional credits go to cekcokGG, ACDevkit and ViceHook. Third-party licenses and attributions are included in **garuda_engine\licenses** and **garuda_engine\CREDITS.md**.

---

## Bahasa Indonesia

<p align="center">
  Garuda Launcher dan engine <b>garuda.exe</b> untuk menjalankan build Xbox Series (1.0.2.1) di PC Windows.<br>
  Auto Setting, Anti-Stutter, DLSS / FSR / XeSS + Frame Generation, subtitle Indonesia dan Garuda Mod opsional (F4).
</p>

---

> **Penting.** Repositori ini **tidak berisi file game, save, atau alat pembuka konten berbayar**.
> Anda harus memiliki salinan game sendiri secara sah. Garuda Launcher hanya menjalankan file game yang sudah ada di PC Anda.

## Daftar isi

1. [Apa ini](#apa-ini)
2. [Isi repositori: `source` dan `release`](#isi-repositori-source-dan-release)
3. [Kebutuhan sistem](#kebutuhan-sistem)
4. [Cara pasang (pemain)](#cara-pasang-pemain)
5. [Jalan pertama: kompilasi shader](#jalan-pertama-kompilasi-shader)
6. [Tab Auto Setting](#tab-auto-setting)
7. [Profil konsol: Series S, Series X, PS5 Pro](#profil-konsol-series-s-series-x-ps5-pro)
8. [Konten DLC milik Anda](#konten-dlc-milik-anda)
9. [Bahasa Indonesia dan Garuda Mod (F4)](#bahasa-indonesia-dan-garuda-mod-f4)
10. [Upscaler, Frame Generation, dan Runtimes](#upscaler-frame-generation-dan-runtimes)
11. [Hasil uji performa (RTX 3060 8 GB)](#hasil-uji-performa-rtx-3060-8-gb)
12. [Di mana data disimpan](#di-mana-data-disimpan)
13. [Build dari source](#build-dari-source)
14. [Update otomatis](#update-otomatis)
15. [Pemecahan masalah](#pemecahan-masalah)
16. [Changelog](#changelog)
17. [Kredit dan lisensi](#kredit-dan-lisensi)

---

## Apa ini

**Garuda Launcher** adalah launcher WPF (C#) yang menyiapkan dan menjalankan **garuda.exe**, engine GPL-3.0
berbasis VODKA dari keluarga larp dengan patch Garuda. Launcher juga mengambil rujukan dari AMER dan Whiskey.

- Antarmuka rilis GitHub memakai **English** untuk profil baru. Pilih **Bahasa Indonesia** dari menu bahasa launcher.
- **Auto Setting**: membaca hardware PC, memperbaiki penyebab stutter secara otomatis, dan memilih setting terbaik.
- **Subtitle dan teks game Bahasa Indonesia** tersedia melalui paket `id-ID.lpack` dari cekcokGG. Terjemahan nonaktif secara bawaan.
- **Garuda Mod** untuk mode cerita disertakan dan nonaktif pada instalasi baru. Aktifkan di tab **Mod** untuk membuka menu **F4** berbahasa Inggris.
- Profil konsol **Xbox Series S / Series X / PS5 Pro** (PS5 Pro diport dari VODKA v0.8.0).
- **DLSS / DLAA / FSR / XeSS**, Frame Generation (DLSS-G, FSR FG, XeSS FG), Reflex, batas FPS, mode layar.
- Halaman **Runtimes** untuk mengunduh runtime resmi NVIDIA / AMD / Intel (tidak dibundel).
- Tab **Save Game** (backup otomatis, hanya backup terbaru yang disimpan), **Diagnostik**, **Konsol & Log**.
- Deteksi otomatis **controller Xbox dan PlayStation**, termasuk DualShock 4 (PS4) melalui USB dan Bluetooth.

## Isi repositori: `source` dan `release`

Folder `source/` tersedia di repositori. Paket siap pakai diunduh dari GitHub Releases. Struktur di bawah juga memperlihatkan folder `release/` yang dipakai saat menyiapkan paket.

```
garuda_release/
├── README.md                         ← dokumen ini
├── CHANGELOG.md                      ← riwayat perubahan
├── source/                           ← KODE SUMBER (untuk developer)
│   ├── launcher/                     ← Garuda Launcher (C# / WPF, .NET Framework 4.x)
│   │   ├── *.cs                      ← MainWindow, Core, AutoTune, AmerBackend, ...
│   │   ├── build-launcher.ps1        ← skrip build (csc bawaan Windows)
│   │   └── assets/                   ← logo, ikon, banner, garuda_weather_fix.dll
│   ├── weather-fix/                  ← sumber Rust garuda_weather_fix.dll (opsi "Dynamic Weather Fix")
│   └── engine/
│       └── garuda-engine-src-0488c60.zip   ← sumber lengkap garuda.exe (GPL-3.0)
└── release/                          ← SIAP PAKAI (untuk pemain)
    └── Garuda-Launcher/
        ├── Garuda-Launcher.exe       ← build rilis (data di %LOCALAPPDATA%\GarudaLauncher)
        ├── launcher-assets/
        └── garuda_engine/
            ├── bin/
            │   ├── garuda.exe        ← engine, build generik x86-64-v3 (semua CPU AVX2)
            │   ├── SDL3.dll, msvcp140.dll, vcruntime140*.dll
            │   ├── D3D12/D3D12Core.dll        ← DirectX 12 Agility SDK
            │   ├── shader-replace/            ← shader pengganti (perbaikan visual)
            │   ├── lang/id-ID.lpack           ← subtitle & teks Indonesia
            │   └── mods/
            │       ├── ViceHook.dll           ← pemuat script/native untuk mod
            │       ├── GarudaMod.asi.disabled ← aktifkan di tab Mod untuk memakai menu F4
            │       └── GarudaMod/             ← data menu (bahasa, tema, daftar kendaraan, ...)
            ├── cpu/
            │   ├── garuda-generic.exe         ← build generik (cadangan)
            │   └── garuda-adl.exe             ← build Alder Lake+ (AVX-VNNI), dipilih otomatis bila CPU mendukung
            ├── licenses/                       ← lisensi pihak ketiga
            ├── LICENSE.txt                     ← GPL-3.0 (engine)
            └── CREDITS.md
```

**Yang sengaja TIDAK ada di rilis:** file game, save game, setting pribadi, cache shader, mod pribadi
(mis. mod ganti karakter/outfit), loader VISE, dan DLL apa pun yang mem-bypass lisensi/kepemilikan konten.

## Kebutuhan sistem

| Komponen | Minimum | Disarankan |
|---|---|---|
| OS | Windows 10 22H2 x64 | Windows 11 23H2+ x64 |
| CPU | x86-64-v3 (AVX2, FMA, BMI2): Intel Haswell+ / AMD Zen+ | Intel 12th gen+ (otomatis memakai build Alder Lake) / Ryzen 5000+ |
| RAM | 16 GB | 32 GB (mode pipeline "Semua (Anti-Stutter)" butuh ±20 GB) |
| GPU | DirectX 12 Ultimate (Shader Model 6.6, mesh shader, ray tracing): RTX 20, RX 6000, Arc A | RTX 30/40/50 8 GB+ |
| VRAM | 6 GB | 8 GB (Series S), 12 GB+ (Series X / PS5 Pro) |
| Disk | 30 GB kosong untuk cache shader (SSD NVMe) | 50 GB+ |
| Driver | NVIDIA 572.16+, AMD Adrenalin 25.x, Intel Arc terbaru | terbaru |
| Lainnya | Hardware-accelerated GPU scheduling (HAGS) **aktif** untuk DLSS Frame Generation | |

## Cara pasang (pemain)

**-win64.zip** adalah paket Windows untuk instalasi baru dan update otomatis. Isinya meliputi launcher, engine Windows x64, aset tampilan, mod opsional, dan subtitle Indonesia.

1. Untuk instalasi baru, unduh **`Garuda-Launcher-0.0.7-win64.zip`** dari [GitHub Releases](https://github.com/hmei7-id/garuda-launcher/releases/latest) dan ekstrak ke SSD, misalnya `D:\Garuda-Launcher`.
   Hindari `C:\Program Files` (folder itu tidak bisa ditulisi tanpa admin).
2. Pastikan game Anda (folder yang berisi `game_scarlett_master.exe`) sudah ada di PC.
3. Jalankan **`Garuda-Launcher.exe`**.
   - Launcher mencari folder game otomatis (`C:\Games\project`, `D:\Games\project`, ...). Jika tidak ketemu, pilih manual di
     **Pengaturan → Game & Lokasi**.
4. Pada jalan pertama, **Auto Setting** langsung memeriksa PC dan memilih setting terbaik (lihat di bawah).
5. Buka halaman **Runtimes** dan pasang runtime yang dibutuhkan (DLSS / FSR / XeSS). Semua diunduh dari sumber resmi
   dan diverifikasi SHA-256.
6. Tekan **MAIN SEKARANG**, tombol **Segitiga** pada PlayStation, atau **Y** pada Xbox.

## Jalan pertama: kompilasi shader

Pada jalan pertama engine menerjemahkan dan mengompilasi semua shader game (±95.000 pipeline). Ini **sekali saja**:

- Klik **Siapkan Shader** di launcher (disarankan) atau langsung Main.
- Bisa memakan **15–25 menit** dan beberapa GB di folder `garuda_engine\cache`.
- Setelah selesai, loading berikutnya jauh lebih cepat dan tidak ada patah-patah karena kompilasi shader.
- **Jangan hapus** folder `garuda_engine\cache` kecuali ingin mengulang proses ini.

## Tab Auto Setting

Tab baru **Auto Setting** membaca PC, memeriksa semua penyebab stutter yang diketahui, memperbaikinya, dan menyarankan
setting per hardware. Bisa dipakai dari antarmuka atau dari command line.

### Yang dideteksi

| Bagian | Cara deteksi |
|---|---|
| CPU | CPUID langsung: x86-64-v3 (AVX2/FMA/BMI2) dan fitur Alder Lake (AVX-VNNI), jumlah core/thread |
| RAM | RAM fisik dan batas commit (RAM + pagefile) |
| GPU | Vendor, nama, VRAM, versi driver, jumlah GPU PCI nyata (layar virtual tidak dihitung), kelas GPU 1–5 |
| Layar | Resolusi dan refresh rate layar utama |
| Windows | Versi/build, HAGS, power plan |
| Disk | Ruang kosong di drive cache shader |

### Pemeriksaan Anti-Stutter (diperbaiki otomatis bila bertanda OTOMATIS)

| Pemeriksaan | Masalah yang dicari | Perbaikan |
|---|---|---|
| **Cache shader NVIDIA Unlimited** | Batas cache shader driver bawaan (±10 GB) membuat driver membuang shader lama → kompilasi ulang dan stutter | Menulis profil driver: shader cache = **Unlimited** + bit shader heap (`garuda.exe nvprofile`, 1× UAC) |
| Pembersihan cache DirectX | Storage Sense / Disk Cleanup otomatis menghapus cache shader DirectX | Menonaktifkan autorun "DirectX Shader Cache" (1× UAC) |
| Mode kompatibilitas | Compat layer (mis. WIN8RTM) pada launcher/engine memperlambat loading dan memicu FPS drop | Dihapus dari registry pengguna |
| GPU pilihan | Laptop/PC hybrid menjalankan engine di GPU terintegrasi | `GpuPreference=2` (performa tinggi) untuk garuda.exe |
| Ruang disk | < 20 GB kosong di drive cache | Peringatan |
| Memori | RAM/commit kurang untuk mode pipeline penuh | Peringatan + rekomendasi mode "Terlihat" |
| Driver | Driver terlalu lama | Peringatan |
| HAGS | HAGS mati (DLSS FG tidak bisa jalan) | Petunjuk |
| Power plan | Power plan hemat daya | Petunjuk |
| Build CPU | CPU tidak punya AVX-VNNI tapi memakai build Alder Lake (crash) atau sebaliknya | Menukar `garuda.exe` dengan build yang cocok dari folder `cpu\` |
| Remapper / Overlay | DS4Windows/Steam Input/overlay yang bisa crash dengan FG | Info |
| Ray Reconstruction | RR aktif di kartu kelas menengah (terukur −18% FPS di RTX 3060) | Peringatan + rekomendasi mati |
| Ukuran chunk geometri | Override 4 MiB pada RTX 3060 8 GB | Peringatan dan petunjuk untuk kembali ke ukuran otomatis |

- Perbaikan yang butuh admin dikumpulkan ke **satu** jendela UAC. Jika ditolak, launcher tidak bertanya lagi hari itu.
- Toggle **Perbaiki otomatis saat launcher dibuka** bisa dimatikan di tab ini.

### Rekomendasi setting

Dihitung dari hardware, setiap baris menampilkan **nilai sekarang → rekomendasi** beserta alasannya:

- **Profil konsol**: Series S untuk VRAM < 11,5 GB; Series X untuk 12 GB+ kelas atas; PS5 Pro hanya untuk kartu
  kelas tertinggi dengan 16 GB+.
- **Resolusi**: mengikuti layar; resolusi render internal **tidak pernah di bawah 720p**.
- **Upscaler**: DLSS di RTX, XeSS di Intel Arc, FSR di lainnya.
- **Frame Generation 2x**: DLSS-G di RTX 40+, XeSS FG di RTX 20/30 (lebih ringan dari DLSS-G INT8), FSR FG di lainnya.
- **Batas FPS**: 30/40/60 sesuai kelas GPU dan refresh layar.
- **Persiapan pipeline**: "Semua (Anti-Stutter)" dengan RAM 30 GB+, selain itu "Terlihat".
- **Detail tekstur**: diturunkan hanya bila VRAM tidak cukup.
- **Ray Reconstruction**: mati di bawah kelas x080 / 12 GB.

Rekomendasi **diterapkan otomatis hanya pada instalasi baru** (jalan pertama). Setelah itu hanya diterapkan jika Anda
menekan **Terapkan Rekomendasi**. Kontrol, mod, bahasa, dan efek layar tidak pernah diubah.

### Command line

```powershell
Garuda-Launcher.exe --autotune                 # laporan lengkap (tidak mengubah apa pun)
Garuda-Launcher.exe --autotune-apply           # terapkan rekomendasi
Garuda-Launcher.exe --autotune-fix nv_cache,dx_autoclean   # jalankan perbaikan tertentu
Garuda-Launcher.exe --print-command            # tampilkan perintah + environment engine
```

## Profil konsol: Series S, Series X, PS5 Pro

| Profil | Untuk | Catatan |
|---|---|---|
| **Xbox Series S** (Lockhart) | Kartu 6–8 GB | Memori dan bandwidth jauh lebih ringan, frame pacing paling stabil. Disarankan untuk RTX 3060/4060 8 GB. |
| **Xbox Series X** (Anaconda) | Kartu 12 GB+ | Tekstur, vegetasi, bayangan, jarak pandang penuh; mendukung 1440p/4K. |
| **PS5 Pro** (port dari VODKA v0.8.0) | Kartu 16 GB+ kelas atas | Series X + **47 detail grafis** (BVH ultra, GI/pantulan/bayangan high, tessellation, tekstur kendaraan/senjata/ped ultra), Reflex Boost di NVIDIA, Ray Reconstruction otomatis di kartu 12 GB+. Detail ini masuk kelompok `[untested]` milik game dan hanya mengubah setting game (tidak ada kompilasi ulang shader). |

Mematikan PS5 Pro mengembalikan hanya nilai yang masih sama dengan nilai PS5 Pro; nilai yang Anda ubah sendiri tetap.
Pada kartu 8 GB launcher menampilkan peringatan (terukur sekitar −33% FPS dan VRAM hampir penuh).

## Konten DLC milik Anda

Di **Pengaturan → Lanjutan & Stream → Konten DLC Milik Anda** ada dua toggle (port dari VODKA v0.8.0):

- **Ultimate Edition** (`9PN4LLBR8RCH`)
- **Vice City Pack** (`9PLVSSH8849X`)

Toggle ini memberi tahu engine (`LARP_OWNED`) konten mana yang **Anda miliki**, persis seperti di VODKA.
**Aktifkan hanya jika Anda membeli konten tersebut.** Rilis ini tidak menyertakan alat pembuka konten berbayar.

## Bahasa Indonesia dan Garuda Mod (F4)

**Subtitle dan teks game**: `garuda_engine\bin\lang\id-ID.lpack` (650.331 entri, dari
[cekcokGG v0.6.8](https://github.com/jati251/cekcokGG/releases/tag/v0.6.8) karya jati251, GPL-3.0) nonaktif secara bawaan.
Untuk mengaktifkannya, pilih **Bahasa Indonesia** di **Beranda → Bahasa Subtitle**. Pilihan berlaku saat game dimulai berikutnya.
Bahasa antarmuka launcher bisa dipilih secara terpisah.

**Controller PS4** terdeteksi otomatis lewat USB atau Bluetooth, termasuk saat disambungkan ketika launcher terbuka.
Untuk Bluetooth, tahan **Share + PS** sampai lampu berkedip, lalu pasangkan **Wireless Controller** dari pengaturan Windows.
Dalam mode kontrol **Otomatis**, ikon tombol mengikuti DualShock 4 saat aktif. Jika controller Xbox juga terhubung,
gunakan salah satu controller untuk mengambil alih navigasi launcher. Gunakan **L1/R1** untuk pindah tab dan **Silang** untuk memilih.

**Garuda Mod 0.12.0** disertakan di `garuda_engine\bin\mods` dan nonaktif pada instalasi baru. Aktifkan
**GarudaMod.asi** di tab **Mod** dan tekan **F4** dalam mode cerita offline. Bahasa menu bawaan adalah Inggris dan dapat
diubah dari pengaturan Garuda Mod. ViceHook tetap aktif.

| Fungsi | Tombol |
|---|---|
| Buka / tutup menu | **F4** |
| Mode Rekam Bersih | F3 |
| Pengamat Hantu | F1 |
| Noclip | F11 |
| Orang Pertama | F12 |
| Mode Spooner | Home |

Semua hotkey bisa diubah di menu **Pengaturan → Hotkey**. Log masalah: `garuda_engine\bin\mods\ViceHook.log`.
Mod hanya untuk mode cerita offline.

Mod lain (`.dll` / `.asi`) bisa dipasang dari tab **Mod** di launcher.

### Aplikasi Musik (Gabungan Spotify + Apple Music + YouTube Music)

Pilih **Mod → Aplikasi Musik → Semua (Spotify + Apple + YT Music)** (default pada instalasi baru), **Spotify**, **Apple Music**, **YouTube Music**, atau **Mati**. Pada mode **Semua**, ketiga aplikasi hadir bersamaan di layar ponsel 3D dalam game dan memakai satu menu pemilih **F8** (**Garuda Music Hub**) agar tidak saling tabrakan. Pilih layanan yang memakai slot radio mobil di **Stasiun Radio Mobil (Mode Gabungan)**.

- **Ponsel 3D dalam Game**: Spotify, Apple Music, dan YT Music masing-masing memiliki ikon sendiri di menu ponsel.
- **Menu F8 Gabungan (Bebas Tabrakan)**: Saat ponsel disimpan, tekan **F8** untuk membuka **Garuda Music Hub** dengan 3 pilihan (`1. Spotify`, `2. Apple Music`, `3. YouTube Music`), atau buka langsung lewat **Ctrl+F1** (Spotify), **Ctrl+F2** / **L1 + R1 + D-pad Atas** (Apple Music), atau **Ctrl+F3** (YouTube Music).
- **Spotify**: Buka Spotify untuk Windows dan masuk ke akun. Tutup panduan masuk dengan **F1** atau **R3** (tidak bentrok dengan `F6`).
- **Apple Music**: Buka Apple Music untuk Windows, gunakan bahasa Inggris, tampilkan sidebar, lalu masuk ke akun.
- **YouTube Music**: Buka [Pear Desktop](https://github.com/pear-devs/pear-desktop/releases) (aplikasi desktop YouTube Music) dan pilih lagu/playlist.

Mod ini berasal dari [Spotify App Mod oleh LimPack](https://github.com/LimPack1/Spotify-app-mod-GTVI), [Apple Music VI oleh maddenaims](https://github.com/maddenaims/Apple-Music-VI), YouTube Music for Darner (`1.1.2`), [VISE oleh letilav0](https://github.com/letilav0/VISE), `vi_radio` oleh c4k3ss, dan [ViceHook oleh 0x000NULL](https://github.com/0x000NULL/vicehook).

### Pemilih Engine (Garuda / LARP), Folder Cache (Wajib SSD), Precompile Otomatis CPU & Tutorial Update v0.0.3 → v0.0.7 Tanpa Recompile Ulang

- **Pemilih Engine (Garuda Engine vs LARP More Better)**: Pilih langsung antara **Garuda Engine (`garuda.exe`)** atau **LARP More Better (`larp.exe`)** dari **Beranda** atau **Pengaturan → Game & Path** (dilengkapi unduh & pasang satu klik terverifikasi SHA-256 dari [git.gtahub.st/larp-more-better](https://git.gtahub.st/larp-more-better/larp-more-better/releases), atau pilih `larp.exe` yang sudah ada). Tiap engine otomatis mendeteksi dan memisahkan cache shadernya sendiri agar cache Garuda dan LARP tidak tercampur.

- **Pilih Folder Cache & Deteksi HDD→SSD**: Buka **Pengaturan → Game & Path → Folder Cache Shader**. Launcher mendeteksi HDD vs SSD (NVMe/SATA) otomatis tanpa hak admin; jika berada di HDD akan muncul peringatan jelas di **Beranda** dan **Auto Setting** disertai tombol satu klik untuk pindah ke SSD.
- **Auto Deteksi CPU & Precompile Inkremental**: Klik **Prepare Shaders** untuk mendeteksi jumlah core/thread CPU, RAM, dan GPU secara otomatis, memeriksa shader yang sudah dicompile, **hanya mengcompile shader yang belum ada**, dan menampilkan kartu loading/progres real-time.
- **Ganti Resolusi Tidak Perlu Recompile Ulang Shader**: Cache shader (`cache/shaders/`) tidak bergantung pada resolusi layar atau skala upscaler, sehingga mengganti resolusi (720p/1080p/1440p/4K) tidak perlu recompile ulang.

#### Tutorial Update dari v0.0.3 – v0.0.6 ke v0.0.7 TANPA Recompile Ulang Shader

Cache shader dari **v0.0.3 hingga v0.0.6** **100% kompatibel** dengan **v0.0.7** karena file engine (`garuda.exe`, `garuda-adl.exe`, `garuda-generic.exe`) dan `shader-replace/` identik 100%, serta folder `garuda_engine/cache/` tidak pernah disertakan atau ditimpa oleh ZIP rilis.

1. **Cara A — Update Otomatis (Disarankan):** Tutup game, buka **Garuda-Launcher.exe** lama (`v0.0.3`–`v0.0.6`), lalu klik **Beranda → Cek Update** (atau **Backup & Alat → Update Launcher → Update Sekarang**). Folder `garuda_engine/cache/`, build CPU engine, save, dan pengaturan tetap utuh (**0 shader recompile**).
2. **Cara B — Timpa Manual (`Garuda-Launcher-0.0.7-win64.zip` ke v0.0.3):**
   - Tutup game dan **Garuda-Launcher.exe** sepenuhnya.
   - **JANGAN hapus** folder `Garuda-Launcher\garuda_engine\cache`.
   - Ekstrak `Garuda-Launcher-0.0.7-win64.zip` menimpa langsung folder `Garuda-Launcher` lama dan pilih **Replace / Timpa semua file**.
   - Buka **Garuda-Launcher.exe** yang baru. Jika sebelumnya di v0.0.3 Anda memakai build CPU **Alder Lake+** (`garuda-adl.exe`) lewat Auto Setting, cek **Auto Setting** agar build CPU yang sama tetap terpakai.
3. **Pindah Cache Lama dari HDD ke SSD Tanpa Recompile:** **Salin (copy)** dulu folder `garuda_engine\cache` lama ke SSD (misalnya `F:\GarudaCache`), lalu pilih folder tersebut di **Pengaturan → Game & Path → Pilih Folder Cache**. Semua shader tercompile langsung terdeteksi dan dipakai ulang!

## Upscaler, Frame Generation, dan Runtimes

Runtime vendor **tidak dibundel**. Halaman **Runtimes** mengunduhnya dari sumber resmi dan memeriksa SHA-256:

| Runtime | Dipakai untuk |
|---|---|
| NVIDIA Streamline + DLSS (`nvngx_dlss.dll`) | DLSS / DLAA |
| DLSS Frame Generation (`nvngx_dlssg.dll`) | DLSS-G (RTX 40+, atau INT8 di RTX 30) |
| DLSS Ray Reconstruction (`nvngx_dlssd.dll`) | RR (opsional, berat) |
| AMD FidelityFX | FSR 3.1 + FSR Frame Generation |
| Intel XeSS / XeSS FG | XeSS SR dan XeSS Frame Generation (juga jalan di RTX 20/30) |

Ikuti tahap pemasangan di bar progres tiap paket. Jika gagal, pilih **Coba lagi** atau buka **Konsol** untuk melihat detailnya.

Tips:

- **RTX 30 (8 GB)**: Series S, 720p → 1080p DLSS Quality, XeSS FG 2x, batas 30 FPS (ditampilkan 60).
- **RTX 40/50**: DLSS-G 2x native.
- **AMD / lainnya**: FSR 3.1 + FSR FG 2x.

## Hasil uji performa (RTX 3060 8 GB)

PC uji: i7-12700F, 32 GB RAM, RTX 3060 8 GB, driver 621.24, 1080p 120 Hz. Rute: jalan kaki di kota ±3 menit,
dari save yang sama, FPS = frame game (sebelum Frame Generation).

| Profil | FPS rata-rata | FPS min (5 dtk) | VRAM maks | Kesimpulan |
|---|---|---|---|---|
| Series S, 720p→1080p DLSS, XeSS FG 2x (uji 1) | 27,2 / 29,4 | 23,5 / 22,6 | 7,7 GB | **Disarankan** |
| Series S, sama (uji 2, untuk mengukur noise) | 28,6 / 25,2 | 21,3 / 22,9 | 7,5 GB | Selisih uji 1–2 = jumlah draw call adegan (6,7k vs 9,4k), bukan setting |
| Series S + Ray Reconstruction | 23,2 / 20,9 | 19,9 / 19,5 | 7,5 GB | −18%: tidak disarankan di kartu 8 GB |
| PS5 Pro (+RR, Reflex Boost) | 19,2 / 16,9 | 15,4 / 15,1 | 7,7 GB | −33%: hanya untuk kartu 16 GB+ |

### Engine Garuda (basis VODKA 0.8.0) vs Garuda 2.3 (basis VODKA 0.7.7)

Uji bergantian 3 + 3 run, rute dan save sama, setting Series S + DLSS + XeSS FG 2x:

| Ukuran | Garuda 2.3 | Engine rilis (VODKA 0.8.0) |
|---|---|---|
| FPS per beban adegan (< 5k / 5–6,5k / > 8k draw) | 32,7 / 29,6 / 24,4 | 32,2 / 29,8 / 24,4 (sama) |
| Frame terlama (per run) | 210 / 249 / 827 ms | 151 / 58 / 67 ms |
| p99 frame time (menit pertama di dunia) | 107–160 ms | 49–64 ms |
| Masuk dunia (rata-rata) | 159 dtk | 143 dtk |
| VRAM maksimum | 7,73–7,94 GB | 7,68–7,79 GB |
| Crash / device removed | 0 | 0 |

FPS sama, tetapi patah-patah jauh berkurang, loading lebih cepat, dan VRAM sedikit lebih hemat.

Catatan: FPS di game ini sangat bergantung pada jumlah draw call di layar (lalu lintas, pejalan kaki). Bandingkan
setting hanya dari rute dan save yang sama.

## Update otomatis

- Setiap kali dibuka, launcher memeriksa `https://github.com/hmei7-id/garuda-launcher/releases/latest`
  (satu permintaan kecil).
- Jika ada versi lebih baru dan game tidak berjalan:
  1. Tanda tangan `SHA256SUMS.txt.sig` dicek dengan kunci publik rilis Garuda yang tertanam di launcher. Jika tidak
     cocok, atau rilis tidak bertanda tangan, tidak ada yang dipasang.
  2. Launcher mengunduh `*-win64.zip`. Manifest dipakai untuk mengetahui file yang berubah dan memberi tahu pengguna jika engine ikut diperbarui.
  3. Zip disimpan di `%LOCALAPPDATA%\GarudaLauncher\updates` dan dicocokkan dengan `SHA256SUMS.txt`.
  4. File dipasang di atas folder launcher. Launcher lama disimpan sementara sebagai `Garuda-Launcher.old.exe` dan
     dihapus saat launcher dibuka lagi.
  5. Launcher membuka diri lagi.
- Update mempertahankan preferensi bahasa dan subtitle, save, `garuda_engine\cache`, setting Garuda Mod
  (`mods\GarudaMod\*.ini`), dan `bindings.ini`.
- Build CPU yang dipakai (generik / Alder Lake) dipertahankan.
- Cek manual: tombol **Cek Update** di Beranda atau di **Backup & Alat → Update Launcher**.
- Beranda menampilkan versi baru saat tersedia. Setelah update otomatis, launcher menampilkan changelog sekali saat dibuka kembali.
- Bisa dimatikan di **Backup & Alat → Update Launcher** ("Cek update saat launcher dibuka" / "Pasang update otomatis").
- CLI: `Garuda-Launcher.exe --update-check` (cek saja), `--update-apply` (unduh + pasang), `--update-rollback` (kembali ke versi sebelumnya).
- **Rollback:** sebelum memasang update, file yang akan diganti disalin ke
  `%LOCALAPPDATA%\GarudaLauncher\updates\rollback` (hanya salinan terbaru). Tombol **Kembali ke <versi>** di kartu
  Update Launcher memakainya. Versi yang ditinggalkan tidak dipasang otomatis lagi.
- **Folder terproteksi:** jika launcher ada di folder yang tidak bisa ditulis (mis. `C:\Program Files`), update
  otomatis hanya memberi tahu. Tombol **Update Sekarang** meminta izin Administrator sekali lalu memasangnya. Lebih
  praktis: taruh launcher di folder biasa seperti `D:\Garuda-Launcher`.

### Cara update dari EXE atau ZIP

1. **Otomatis.** Tutup game dan buka **Garuda-Launcher.exe** yang sudah terpasang. Jika pemasangan otomatis dimatikan, pilih **Beranda → Cek Update** atau **Backup & Alat → Update Launcher → Update Sekarang**.
2. **Update manual.** Tutup game dan launcher, lalu ekstrak **-win64.zip** ke folder `Garuda-Launcher` yang sudah ada. Biarkan `garuda_engine/cache` di tempatnya. Jika memakai build engine berbeda atau mod kustom, pakai updater bawaan untuk mempertahankan pilihan engine dan konfigurasi mod.
3. Buka **Garuda-Launcher.exe** dari folder hasil ekstrak dan periksa versi di **Backup & Alat → Update Launcher**.

### Aset setiap rilis

| File | Isi |
|---|---|
| `Garuda-Launcher-<versi>-win64.zip` | Paket lengkap berisi launcher, engine, mod, dan bahasa. Dipakai untuk instalasi baru dan update. |
| `MANIFEST.txt` | SHA-256 setiap file paket. |
| `SHA256SUMS.txt` | SHA-256 paket Windows dan `MANIFEST.txt`. |
| `SHA256SUMS.txt.sig` | Tanda tangan RSA-3072 / SHA-256 atas `SHA256SUMS.txt` (base64). |

Untuk maintainer: semua aset dibuat oleh `tools\make-release.ps1 -Version <versi>` dari `release\Garuda-Launcher`.
Gunakan `dist\release-notes.md` untuk deskripsi rilis agar panduan instalasi dan update tercantum di setiap versi.
Kunci privat penanda tangan ada di `%USERPROFILE%\.garuda-release\signing-key.xml` di PC maintainer dan tidak
pernah masuk repo. Jika kunci itu hilang, launcher yang sudah terpasang tidak bisa menerima update otomatis lagi;
pengguna harus mengunduh rilis baru secara manual.

**Untuk pemilik repo**, setel `Updater.Version` di `source/launcher/Updater.cs` agar cocok dengan tag `v<versi>`.
Lampirkan ZIP Windows, `MANIFEST.txt`, `SHA256SUMS.txt`, dan `SHA256SUMS.txt.sig` dari skrip pengemasan.

## Di mana data disimpan

| Data | Lokasi |
|---|---|
| Setting launcher, runtime, log | `%LOCALAPPDATA%\GarudaLauncher\` |
| Save game | `%LOCALAPPDATA%\GarudaLauncher\data\` |
| Backup save (hanya yang terbaru) | `%LOCALAPPDATA%\GarudaLauncher\save-backups\` |
| Status Auto Setting | `%LOCALAPPDATA%\GarudaLauncher\autotune.ini` |
| Cache shader | `Garuda-Launcher\garuda_engine\cache\` |
| Setting Garuda Mod | `garuda_engine\bin\mods\GarudaMod\settings.ini` |

Build rilis memakai folder data sendiri (`GarudaLauncher`), jadi tidak bercampur dengan instalasi developer
(`%LOCALAPPDATA%\garuda`) di PC yang sama.

## Build dari source

### Launcher (C# / WPF)

Tidak perlu Visual Studio. Kompiler `csc.exe` bawaan .NET Framework 4.x sudah cukup.

```powershell
cd source\launcher
# Build rilis (data di %LOCALAPPDATA%\GarudaLauncher, hanya mencari engine di samping exe):
New-Item -ItemType Directory -Force ..\..\release\Garuda-Launcher | Out-Null
powershell -ExecutionPolicy Bypass -File .\build-launcher.ps1 -Out ..\..\release\Garuda-Launcher\Garuda-Launcher.exe -Define GARUDA_RELEASE
# Build developer (default GARUDA_LOCAL):
powershell -ExecutionPolicy Bypass -File .\build-launcher.ps1 -Out .\Garuda-Launcher.exe
```

Catatan kode: C# 5 (csc v4), tanpa interpolasi `$""` dan `?.`. File berakhiran CRLF + BOM UTF-8.

| File | Isi |
|---|---|
| `MainWindow.cs` | Jendela, navigasi, halaman Pengaturan/Beranda, argumen CLI |
| `Core.cs` | Konfigurasi, path, `settings.ini` game, profil PS5 Pro |
| `AmerBackend.cs` | Environment dan argumen engine, runtime, DLC (`LARP_OWNED`) |
| `Updater.cs` / `UpdaterUi.cs` | Update otomatis dari GitHub Releases (cek, unduh, SHA-256, pasang) |
| `AutoTune.cs` / `AutoTuneUi.cs` / `AutoTuneStrings.cs` | Tab Auto Setting: deteksi, pemeriksaan, perbaikan, rekomendasi |
| `DriverCacheSync.cs` | Penggabungan cache shader driver NVIDIA saat ID kartu berubah |
| `SaveGames*.cs` | Tab Save Game dan backup |
| `Diagnostics*.cs` | Tab Diagnostik |
| `Strings.cs` | Semua teks Indonesia / English |

### Engine (Rust)

```powershell
# Butuh Rust (rustup, toolchain dari rust-toolchain.toml) dan Windows SDK.
Expand-Archive source\engine\garuda-engine-src-0488c60.zip -DestinationPath .
cd garuda-engine-0488c60
$env:CARGO_TARGET_DIR = "$PWD\target"
# Build generik (semua CPU AVX2):
$env:RUSTFLAGS = "-C target-cpu=x86-64-v3"
cargo build --locked --profile garuda -p larp
# Build Alder Lake+ (butuh AVX-VNNI):
$env:RUSTFLAGS = "-C target-cpu=alderlake"
cargo build --locked --profile garuda -p larp
# Hasil: target\garuda\vodka.exe  → salin sebagai garuda_engine\bin\garuda.exe
```

Exe baru mengubah identitas indeks pipeline (±3 MB), jadi jalan pertama setelah mengganti engine menyusun ulang indeks itu dan loading pertama bisa sedikit lebih lama. Shader baru dikompilasi ulang hanya jika kode penerjemah shader berubah.

### Weather fix (Rust, opsional)

Hanya untuk engine AMER lama. Engine Garuda 2.x sudah punya perbaikan cuaca bawaan (`LARP_WEATHER_FIX`), dan launcher memakainya secara otomatis.

```powershell
cd source\weather-fix
cargo build --release
# Hasil: target\release\garuda_weather_fix.dll → assets\mods\
```

## Pemecahan masalah

| Gejala | Solusi |
|---|---|
| Patah-patah setiap masuk area baru | Tab Auto Setting → **Perbaiki Semua**. Pastikan cache shader NVIDIA = Unlimited dan mode pipeline "Semua". Jangan hapus `garuda_engine\cache`. |
| Loading sangat lama (> 5 menit) setelah jalan pertama | Hapus mode kompatibilitas (Auto Setting memperbaiki otomatis); pastikan cache di SSD. |
| Engine langsung tertutup di CPU non-Intel 12th gen | Auto Setting menukar ke build generik; atau salin `cpu\garuda-generic.exe` ke `bin\garuda.exe`. |
| DLSS Frame Generation tidak muncul | Aktifkan HAGS (Pengaturan Windows → Tampilan → Grafis), restart PC. Di RTX 20/30 pakai XeSS FG. |
| FPS turun drastis / VRAM penuh | Kembali ke Series S, matikan Ray Reconstruction, atau turunkan Detail Tekstur. |
| Menu F4 tidak muncul | Aktifkan **GarudaMod.asi** di tab **Mod** dan periksa `garuda_engine\bin\mods\ViceHook.log`. |
| Overlay FPS/OSD crash dengan FG | Tutup overlay pihak ketiga (RTSS/Afterburner OSD). |

Laporan bug: lampirkan hasil `Garuda-Launcher.exe --autotune` dan log dari tab **Konsol** (tombol Simpan Log).

## Changelog

Riwayat lengkap ada di [CHANGELOG.md](CHANGELOG.md).

### 0.0.6 · progres runtime dan update launcher

- Tab Runtimes menampilkan tahap pemasangan, hasil, dan tombol **Coba lagi** untuk paket yang gagal. Progres update launcher tampil di **Beranda** dan **Backup & Alat**.
- **-win64.zip** menjadi satu-satunya paket untuk instalasi dan update.

### 0.0.5 · perbaikan update dari launcher lama

- Launcher lama dapat memasang pembaruan saat jendelanya masih terbuka.

### 0.0.4 · bahasa dan controller PS4

- Instalasi baru dari GitHub dibuka dalam bahasa Inggris dengan terjemahan game Indonesia nonaktif.
- Deteksi DualShock 4 melalui USB dan Bluetooth diperbaiki. Bahasa dan subtitle yang sudah disimpan tetap berlaku.
- Notifikasi update tampil di Beranda, dan changelog ditampilkan setelah update. Installer runtime memverifikasi seluruh paket sebelum mengganti file.
- Garuda Mod nonaktif pada instalasi baru dan memakai bahasa Inggris saat diaktifkan.

### 0.0.3 · pemeriksaan ukuran chunk geometri

- Auto Setting memberi peringatan jika profil RTX 3060 8 GB memaksa chunk 4 MiB. Engine 2.4.6 memilih 2 MiB secara otomatis selama pengujian.

### 0.0.2: gambar bersih saat kamera berpindah shot

- Engine 2.4.6: upscaler dan Frame Generation (termasuk XeSS FG) mulai dari awal saat kamera cutscene berpindah shot
  atau melompat jauh, sehingga shot sebelumnya tidak membayang. Tanpa biaya FPS; matikan dengan `LARP_CAMERA_CUT_RESET=0`.

### 0.0.1: rilis pertama di repo baru

- Penomoran versi dimulai lagi dari 0.0.1; isinya mencakup semua fitur 2026.12.19 sampai 2026.12.19.10.
- **Pengguna launcher 2026.12.19.x:** unduh paket `-win64.zip` terbaru sekali secara manual dan ekstrak di atas
  folder lama (save, cache shader, dan setting tetap). Update berikutnya terpasang otomatis lagi.
- Nama produk kini **Garuda | hmei7.id** (judul jendela, info `garuda.exe`, banner dan kredit Garuda Mod).
- Engine 2.4.5 (basis VODKA v0.8.0): keluar ke desktop dari F10, hujan terlihat jelas, terjemahan tanpa restart,
  perbaikan hujan/cuaca/parasut untuk versi game 1.0.2.1. Shader tidak dikompilasi ulang.
- Launcher: Auto Setting, profil konsol, DLC milik Anda, Kekuatan Hujan, update otomatis bertanda tangan + rollback,
  Cek Engine, log engine.

## Kredit dan lisensi

Repositori ini (source launcher, weather-fix, dan engine) dirilis di bawah **GNU GPL v3.0**: lihat file
[`LICENSE`](LICENSE) di root repo. Komponen pihak ketiga tetap di bawah lisensinya masing-masing (daftar di bawah).

- **VODKA oleh skuza** menjadi basis langsung engine. Kode sumber engine Garuda yang dibundel ada di [arsip sumber](source/engine/).
  Ikuti versi terbaru upstream di [VODKA Releases](https://github.com/skuza-oss/vodka/releases/latest).
- **AMER oleh Moriz Brasco** menjadi rujukan desain launcher dan integrasi peluncuran engine. [AMER](https://github.com/MorizBrasco/amer)
- **Whiskey oleh frizzynero** menjadi rujukan antarmuka launcher. [Kredit Whiskey di VODKA](https://github.com/skuza-oss/vodka#credits)
- **larp dan para kontributornya** menyediakan basis lapisan kompatibilitas upstream. [LarpCity / larp](https://github.com/larpcity/larp/)
- **Paket bahasa Indonesia**: [cekcokGG](https://github.com/jati251/cekcokGG) oleh jati251 (GPL-3.0).
- **Garuda Mod**: dibangun dari menu open source karya ACDevkit dan kontributornya (MIT) + **ViceHook** (MIT).
  Lisensi di `garuda_engine/licenses/`.
- **SDL3**: zlib License. **DirectX 12 Agility SDK** dan **Microsoft Visual C++ Runtime**: redistributable Microsoft.
- **Runtime DLSS / FSR / XeSS**: diunduh dari NVIDIA, AMD, dan Intel di bawah lisensi masing-masing (tidak dibundel).
- **Garuda Launcher**: Garuda | hmei7.id.

Proyek ini tidak berafiliasi dengan, atau didukung oleh, pemilik game, Microsoft, Sony, NVIDIA, AMD, maupun Intel.
Semua merek dagang milik pemiliknya masing-masing.
