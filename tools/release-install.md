## Install or update

**Garuda-Launcher-{{version}}-win64.zip** contains the Windows launcher and engine, artwork, optional mods (including the combined Spotify + Apple Music + YouTube Music bundle), and the Indonesian subtitle pack.

### Update from v0.0.3 – v0.0.11 to v{{version}} WITHOUT recompiling shaders

Your existing shader cache is **100% compatible** with v{{version}} (`crates/larp-shader/` and `shader-replace/` remain untouched so the shader translation identity is unchanged, and `garuda_engine/cache/` is never included in the ZIP).

**Method A — Automatic Update (Recommended):**
1. Close the game if it is running.
2. Open your existing **Garuda-Launcher.exe** (`v0.0.3`–`v0.0.11`).
3. Click **Home → Check for Updates** (or **Tools & Saves → Launcher Update → Update Now**). The updater downloads, verifies the RSA signature, preserves `garuda_engine/cache/` and upgrades `garuda.exe` and Indonesian subtitle pack to the latest build, then restarts into v{{version}}.
4. Launch the game — **0 shaders need recompiling**.

**Method B — Manual Overwrite with `Garuda-Launcher-{{version}}-win64.zip`:**
1. Close both the game and **Garuda-Launcher.exe**.
2. **Do NOT delete** your existing `Garuda-Launcher\garuda_engine\cache` folder!
3. Extract `Garuda-Launcher-{{version}}-win64.zip` directly over your existing `Garuda-Launcher` parent folder and choose **Replace all** when Windows prompts. (The ZIP does not contain `garuda_engine/cache/`, so your compiled shaders remain untouched.)
4. Open the updated **Garuda-Launcher.exe**. If you previously installed the Alder Lake+ CPU build (`garuda-adl.exe`) via **Auto Setting**, open **Auto Setting** and re-apply the Alder Lake+ build if prompted so your exact warm pipeline manifest is reused.
5. *(Optional — Moving cache from HDD to SSD without recompiling)*: If the launcher warns that your cache folder is on an HDD, first **copy** your existing `garuda_engine\cache` folder onto an SSD (for example `D:\GarudaCache` or `F:\GarudaCache`), then select that SSD folder in **Settings → Game & Paths → Choose Cache Folder**. All compiled shaders are reused immediately with **0 recompile**.

### Fresh installation
1. Extract **Garuda-Launcher-{{version}}-win64.zip** to a writable folder on an **SSD** (such as `D:\Garuda-Launcher`).
2. Open **Garuda-Launcher.exe** and select your game folder (`game_scarlett_master.exe`) if needed.
3. Click **Prepare Shaders** (auto-detects your CPU cores/threads and only compiles shaders not yet in cache), then click **Play Now**.

---

## Instalasi dan Tutorial Update v0.0.3 – v0.0.11 ke v{{version}} TANPA Recompile Ulang Shader

**Garuda-Launcher-{{version}}-win64.zip** berisi launcher dan engine Windows, aset tampilan, mod opsional (termasuk gabungan Spotify + Apple Music + YouTube Music), dan paket subtitle Indonesia terbaru.

Cache shader Anda dari **v0.0.3 hingga v0.0.11** **100% kompatibel** dengan v{{version}} karena translator shader (`crates/larp-shader/`) dan `shader-replace/` tidak disentuh (identitas cache shader tetap sama), serta folder `garuda_engine/cache/` **tidak pernah** ada di dalam ZIP.

**Cara A — Update Otomatis dari Launcher (Disarankan):**
1. Tutup game jika sedang berjalan.
2. Buka **Garuda-Launcher.exe** lama Anda (`v0.0.3`–`v0.0.11`).
3. Klik **Beranda → Cek Update** (atau **Backup & Alat → Update Launcher → Update Sekarang**). Updater akan mengunduh, memverifikasi tanda tangan digital, mempertahankan folder `garuda_engine/cache/` sekaligus memperbarui `garuda.exe` dan paket subtitle Indonesia ke versi terbaru, lalu membuka v{{version}}.
4. Langsung mainkan — **tidak perlu recompile ulang shader**.

**Cara B — Timpa Manual dengan `Garuda-Launcher-{{version}}-win64.zip` (dari v0.0.3 ke v{{version}}):**
1. Pastikan game dan **Garuda-Launcher.exe** sudah ditutup sepenuhnya.
2. **JANGAN hapus** folder `Garuda-Launcher\garuda_engine\cache` yang sudah ada!
3. Ekstrak `Garuda-Launcher-{{version}}-win64.zip` menimpa langsung ke folder `Garuda-Launcher` lama Anda, lalu pilih **Replace / Timpa semua file** saat diminta Windows. (ZIP tidak menyertakan `garuda_engine/cache/`, jadi semua shader tercompile Anda tetap utuh!)
4. Buka **Garuda-Launcher.exe** yang baru. Jika sebelumnya di v0.0.3 Anda memakai build CPU **Alder Lake+** (`garuda-adl.exe`) lewat Auto Setting, buka **Auto Setting** untuk memastikan build Alder Lake+ tetap aktif agar manifest pipeline hangat langsung terpakai tanpa rebuild.
5. *(Opsional — Pindah folder cache dari HDD ke SSD tanpa recompile)*: Jika launcher mendeteksi folder cache ada di HDD, **salin (copy)** dulu folder `garuda_engine\cache` yang sudah ada ke SSD (misalnya `F:\GarudaCache`), lalu pilih folder SSD tersebut di **Pengaturan → Game & Path → Pilih Folder Cache**. Semua shader lama otomatis terdeteksi dan langsung dipakai tanpa compile ulang!

### Instalasi baru
1. Ekstrak **Garuda-Launcher-{{version}}-win64.zip** ke folder di **SSD** (misalnya `D:\Garuda-Launcher`).
2. Buka **Garuda-Launcher.exe** dan pilih folder game (`game_scarlett_master.exe`) bila diperlukan.
3. Klik **Prepare Shaders** (otomatis mendeteksi CPU agar compile cepat dan hanya mengcompile shader yang belum ada), lalu klik **MAIN SEKARANG**.
