// Texts of the Auto Setting page, the PS5 Pro console profile and the owned add-ons (Indonesian, English).
namespace GarudaLauncher
{
    public static partial class Strings
    {
        private static void AddAutoTuneStrings()
        {
            Add("nav_autotune", "Auto Setting", "Auto Setting");
            Add("at_sub", "Launcher membaca PC Anda, memeriksa penyebab patah-patah (stutter) dan kompilasi ulang shader, memperbaikinya otomatis, lalu menyarankan setting terbaik untuk hardware ini.",
                "The launcher reads your PC, checks the causes of stutter and shader recompiles, fixes them automatically, and recommends the best settings for this hardware.");
            Add("at_scanning", "Memeriksa PC...", "Checking the PC...");
            Add("at_scan_done", "Pemeriksaan selesai.", "Check finished.");
            Add("at_nothing_to_fix", "Tidak ada yang perlu diperbaiki.", "Nothing needs fixing.");
            Add("at_fixing", "Memperbaiki... (setujui jendela UAC Windows jika muncul)", "Fixing... (approve the Windows UAC prompt if it appears)");
            Add("at_fixed", "Auto Setting: {0}", "Auto Setting: {0}");
            Add("at_apply_confirm", "Terapkan setting rekomendasi untuk PC ini? Setting lain (kontrol, mod, bahasa, efek layar) tidak diubah.",
                "Apply the recommended settings for this PC? Other settings (controls, mods, language, screen effects) stay as they are.");
            Add("at_applied", "Setting rekomendasi diterapkan.", "Recommended settings applied.");
            Add("at_first_run_applied", "Pertama kali dijalankan: setting terbaik untuk PC ini dipilih otomatis (lihat tab Auto Setting).",
                "First run: the best settings for this PC were picked automatically (see the Auto Setting tab).");
            Add("at_btn_scan", "Deteksi Ulang", "Detect Again");
            Add("at_btn_fix_all", "Perbaiki Semua ({0})", "Fix All ({0})");
            Add("at_btn_apply", "Terapkan Rekomendasi", "Apply Recommendation");

            Add("at_hw_hdr", "PC Anda", "Your PC");
            Add("at_hw_cpu", "Prosesor", "Processor");
            Add("at_hw_cpu_adl", "mendukung build Alder Lake+ (AVX-VNNI)", "supports the Alder Lake+ build (AVX-VNNI)");
            Add("at_hw_cpu_v3", "build generik (x86-64-v3)", "generic build (x86-64-v3)");
            Add("at_hw_cpu_old", "TIDAK didukung (perlu AVX2)", "NOT supported (needs AVX2)");
            Add("at_hw_ram", "Memori", "Memory");
            Add("at_hw_ram_v", "RAM {0} GB  ·  batas commit (RAM + pagefile) {1} GB", "RAM {0} GB  ·  commit limit (RAM + pagefile) {1} GB");
            Add("at_hw_gpu", "Kartu grafis", "Graphics card");
            Add("at_hw_tier", "kelas {0}/5", "class {0}/5");
            Add("at_hw_display", "Layar", "Display");
            Add("at_hw_os", "Windows", "Windows");
            Add("at_hw_cache", "Cache shader", "Shader cache");
            Add("at_hw_cache_v", "{0}  ·  {1} GB kosong", "{0}  ·  {1} GB free");

            Add("at_checks_hdr", "Pemeriksaan Anti-Stutter ({0} perlu perhatian)", "Anti-Stutter Checks ({0} need attention)");
            Add("at_checks_sub", "Item bertanda OTOMATIS diperbaiki sendiri setiap launcher dibuka. Perbaikan bertanda perisai butuh izin administrator (satu jendela UAC).",
                "Items marked AUTO are fixed by themselves every time the launcher opens. Fixes with a shield need administrator rights (one UAC prompt).");
            Add("at_auto_pill", "OTOMATIS", "AUTO");
            Add("at_st_ok", "OK", "OK");
            Add("at_st_info", "INFO", "INFO");
            Add("at_st_warn", "PERLU", "ATTENTION");
            Add("at_st_fail", "MASALAH", "PROBLEM");

            Add("at_chk_nv_cache", "Cache shader driver NVIDIA (Unlimited)", "NVIDIA driver shader cache (Unlimited)");
            Add("at_nv_cache_ok", "Batas cache shader driver = Unlimited dan bit shader heap aktif. Shader yang sudah dikompilasi tidak akan dibuang driver.",
                "Driver shader cache limit = Unlimited and the shader heap bit is set. Compiled shaders are never thrown away by the driver.");
            Add("at_nv_cache_limited", "Batas cache shader driver BUKAN Unlimited: setelah penuh (~10 GB) driver berhenti menyimpan dan shader dikompilasi ulang setiap sesi = patah-patah. [{0}]",
                "The driver shader cache limit is NOT Unlimited: once full (~10 GB) the driver stops storing and shaders recompile every session = stutter. [{0}]");
            Add("at_nv_cache_missing", "Profil driver NVIDIA belum diatur (cache shader terbatas / shader heap mati): ribuan pipeline akan dikompilasi ulang, loading bisa berjam-jam dan game patah-patah.",
                "The NVIDIA driver profile is not set (limited shader cache / shader heap off): thousands of pipelines would recompile, loading can take hours and the game stutters.");
            Add("at_nv_cache_unknown", "Tidak bisa diperiksa (kode {0}).", "Could not be checked (code {0}).");
            Add("at_nv_cache_noengine", "Engine yang dipilih tidak punya perintah nvprofile; tidak bisa diperiksa.", "The selected engine has no nvprofile command; it cannot be checked.");
            Add("at_fix_nv_cache", "Set Unlimited", "Set Unlimited");

            Add("at_chk_dx_autoclean", "Windows menghapus cache shader DirectX", "Windows deleting the DirectX shader cache");
            Add("at_dx_autoclean_ok", "Pembersihan otomatis Windows tidak menyentuh cache shader DirectX.", "Windows' automatic cleanup leaves the DirectX shader cache alone.");
            Add("at_dx_autoclean_on", "Storage Sense / Disk Cleanup otomatis boleh menghapus cache shader DirectX. Jika terhapus, semua shader dikompilasi ulang (loading lama + stutter).",
                "Storage Sense / automatic Disk Cleanup may delete the DirectX shader cache. When it does, every shader recompiles (long loads + stutter).");
            Add("at_fix_dx_autoclean", "Lindungi cache", "Protect cache");

            Add("at_chk_compat", "Mode kompatibilitas (compat layer)", "Compatibility mode (compat layer)");
            Add("at_compat_ok", "Tidak ada mode kompatibilitas pada launcher atau engine.", "No compatibility mode on the launcher or the engine.");
            Add("at_compat_on", "Mode kompatibilitas aktif pada: {0}. Ini membuat loading 5x lebih lama dan FPS turun.", "Compatibility mode is set on: {0}. It makes loading 5x longer and drops FPS.");
            Add("at_fix_compat", "Hapus", "Remove");

            Add("at_chk_gpu_pref", "GPU yang menjalankan game", "GPU running the game");
            Add("at_gpu_pref_ok", "Windows memakai GPU performa tinggi untuk engine.", "Windows uses the high-performance GPU for the engine.");
            Add("at_gpu_pref_bad", "PC ini punya lebih dari satu GPU; Windows bisa menjalankan game di GPU integrasi (sangat lambat / crash).",
                "This PC has more than one GPU; Windows may run the game on the integrated one (very slow / crashes).");
            Add("at_fix_gpu_pref", "Pakai GPU performa tinggi", "Use high-performance GPU");

            Add("at_chk_disk", "Ruang disk cache shader", "Shader cache disk space");
            Add("at_disk_ok", "{0} GB kosong di drive cache ({1}).", "{0} GB free on the cache drive ({1}).");
            Add("at_disk_low", "Hanya {0} GB kosong di drive cache ({1}): sisakan minimal 20 GB agar cache shader dan pagefile bisa tumbuh.",
                "Only {0} GB free on the cache drive ({1}): keep at least 20 GB free so the shader cache and pagefile can grow.");
            Add("at_chk_cache_ssd", "Jenis drive folder cache (SSD vs HDD)", "Cache folder drive type (SSD vs HDD)");
            Add("at_cache_ssd_ok", "Folder cache berada di SSD ({0}): {1}.", "Cache folder is on an SSD ({0}): {1}.");
            Add("at_cache_hdd_bad", "Folder cache berada di HDD ({0})! Harus pindah ke SSD agar shader cache cepat dan tidak stutter.", "Cache folder is on an HDD ({0})! Switch to an SSD for fast shader loading without stutter.");
            Add("at_fix_cache_ssd", "Pindah ke SSD", "Move to SSD");

            Add("at_chk_memory", "RAM dan pagefile", "RAM and pagefile");
            Add("at_mem_ok", "RAM {0} GB, batas commit {1} GB.", "RAM {0} GB, commit limit {1} GB.");
            Add("at_mem_low_ram", "RAM {0} GB: minimal 16 GB; tutup aplikasi lain dan biarkan pagefile System Managed.", "RAM {0} GB: 16 GB or more is needed; close other apps and keep the pagefile System Managed.");
            Add("at_mem_low_pagefile", "Pagefile kecil (batas commit {1} GB dengan RAM {0} GB): compiler shader bisa crash (os error 1455). Atur pagefile ke System Managed.",
                "Small pagefile (commit limit {1} GB with {0} GB RAM): the shader compiler can crash (os error 1455). Set the pagefile to System Managed.");
            Add("at_fix_open_pagefile", "Buka pengaturan", "Open settings");

            Add("at_chk_driver", "Driver NVIDIA", "NVIDIA driver");
            Add("at_driver_ok", "Versi {0}.", "Version {0}.");
            Add("at_driver_old", "Versi {0}, lebih lama dari 572.16: perbarui untuk DLSS 4 / Frame Generation dan lebih sedikit reset driver.", "Version {0}, older than 572.16: update for DLSS 4 / Frame Generation and fewer driver resets.");
            Add("at_fix_driver", "Unduh driver", "Get driver");

            Add("at_chk_hags", "Hardware-accelerated GPU scheduling", "Hardware-accelerated GPU scheduling");
            Add("at_hags_on", "Aktif (dibutuhkan DLSS Frame Generation).", "On (needed for DLSS Frame Generation).");
            Add("at_hags_off", "Mati: DLSS Frame Generation tidak bisa berjalan tanpanya (XeSS/FSR FG tetap jalan). Perlu restart Windows setelah diubah.",
                "Off: DLSS Frame Generation cannot run without it (XeSS/FSR FG still work). Needs a Windows restart after the change.");
            Add("at_hags_unknown", "Tidak bisa dibaca.", "Could not be read.");
            Add("at_fix_hags", "Aktifkan", "Turn on");

            Add("at_chk_power", "Power plan Windows", "Windows power plan");
            Add("at_power_ok", "{0}.", "{0}.");
            Add("at_power_balanced", "{0}: High Performance membuat CPU tidak turun clock saat loading/streaming.", "{0}: High Performance keeps the CPU from clocking down while loading/streaming.");
            Add("at_fix_power", "High Performance", "High Performance");

            Add("at_chk_cpu", "Build engine untuk CPU ini", "Engine build for this CPU");
            Add("at_cpu_unsupported", "{0} tidak punya AVX2: engine tidak bisa berjalan di CPU ini.", "{0} has no AVX2: the engine cannot run on this CPU.");
            Add("at_cpu_need_generic", "{0} tidak mendukung build Alder Lake (AVX-VNNI) yang terpasang: engine akan crash. Pasang build generik.",
                "{0} does not support the installed Alder Lake build (AVX-VNNI): the engine would crash. Install the generic build.");
            Add("at_fix_cpu_generic", "Pasang build generik", "Install generic build");
            Add("at_cpu_can_adl", "{0} mendukung build Alder Lake+ yang lebih cepat. Catatan: ganti build = pipeline disiapkan ulang sekali.",
                "{0} supports the faster Alder Lake+ build. Note: switching builds prepares the pipelines once more.");
            Add("at_fix_cpu_adl", "Pasang build Alder Lake+", "Install Alder Lake+ build");
            Add("at_cpu_ok_adl", "{0}: build Alder Lake+ (tercepat) terpasang.", "{0}: the Alder Lake+ build (fastest) is installed.");
            Add("at_cpu_ok_generic", "{0}: build generik terpasang (cocok untuk CPU ini).", "{0}: the generic build is installed (right for this CPU).");
            Add("at_cpu_info_adl", "{0}: mendukung build Alder Lake+.", "{0}: supports the Alder Lake+ build.");
            Add("at_cpu_info_v3", "{0}: hanya build generik (x86-64-v3) yang cocok.", "{0}: only the generic build (x86-64-v3) fits.");

            Add("at_chk_remap", "Aplikasi remap controller", "Controller remap apps");
            Add("at_remap_ok", "Tidak ada yang berjalan.", "None running.");
            Add("at_remap_on", "{0} berjalan: bisa menukar tombol atau mengirim tombol dua kali. Tutup saat bermain.", "{0} running: it can swap buttons or send each press twice. Close it while playing.");
            Add("at_chk_overlay", "Overlay", "Overlays");
            Add("at_overlay_on", "{0} berjalan. Jika Frame Generation crash atau FPS turun, coba tutup overlay-nya (OC kartu tetap aktif).",
                "{0} running. If Frame Generation crashes or FPS drops, try closing its overlay (the card overclock stays).");
            Add("at_chk_rr", "Runtime Ray Reconstruction", "Ray Reconstruction runtime");
            Add("at_rr_ok", "nvngx_dlssd.dll terpasang.", "nvngx_dlssd.dll is installed.");
            Add("at_rr_missing", "nvngx_dlssd.dll belum ada: Ray Reconstruction dilewati (pasang dari halaman Runtimes).", "nvngx_dlssd.dll is missing: Ray Reconstruction is skipped (install it from the Runtimes page).");

            Add("at_chk_geometry_chunk", "Ukuran chunk geometri", "Geometry chunk size");
            Add("at_geometry_chunk_auto", "Otomatis. Garuda 2.4.6 memilih 2 MiB saat diuji pada RTX 3060 8 GB.",
                "Automatic. Garuda 2.4.6 selected 2 MiB on the RTX 3060 8 GB test system.");
            Add("at_geometry_chunk_custom", "Override aktif: {0} MiB. Hapus LARP_GEOMETRY_CHUNK_MB di Pengaturan > Lanjutan untuk kembali ke otomatis.",
                "Override active: {0} MiB. Remove LARP_GEOMETRY_CHUNK_MB in Settings > Advanced to restore automatic sizing.");
            Add("at_geometry_chunk_4", "Uji 4 MiB pada RTX 3060 8 GB menunjukkan P99 lebih tinggi, dengan waktu tunggu antrean copy hampir sama. Hapus LARP_GEOMETRY_CHUNK_MB di Pengaturan > Lanjutan untuk kembali ke otomatis.",
                "On the RTX 3060 8 GB, testing 4 MiB showed a higher P99 frame time with similar copy queue waits. Remove LARP_GEOMETRY_CHUNK_MB in Settings > Advanced to restore automatic sizing.");

            Add("at_rec_hdr", "Rekomendasi Setting untuk PC Ini", "Recommended Settings for This PC");
            Add("at_rec_sub", "Dipilih dari GPU, VRAM, layar dan RAM. Resolusi internal tidak pernah di bawah 720p dan kepadatan dunia tidak dikurangi (tidak ada potongan visual).",
                "Picked from the GPU, VRAM, display and RAM. Internal resolution never goes below 720p and world density is not reduced (no visual cuts).");
            Add("at_col_setting", "Setting", "Setting");
            Add("at_col_now", "Sekarang", "Now");
            Add("at_col_rec", "Rekomendasi", "Recommended");
            Add("at_rec_console", "Profil konsol", "Console profile");
            Add("at_rec_res", "Resolusi", "Resolution");
            Add("at_rec_upscaler", "Upscaler", "Upscaler");
            Add("at_rec_fg", "Frame Generation", "Frame Generation");
            Add("at_rec_fps", "Batas FPS (dasar)", "FPS cap (base)");
            Add("at_rec_pipes", "Persiapan pipeline", "Pipeline preparation");
            Add("at_rec_tex", "Detail tekstur", "Texture detail");
            Add("at_rec_rr", "Ray Reconstruction", "Ray Reconstruction");
            Add("at_why_rr_off", "Terlalu berat untuk kartu ini: terukur -18% FPS di RTX 3060 (uji 2026-12-19).", "Too heavy for this card: measured -18% FPS on an RTX 3060 (2026-12-19 test).");
            Add("at_why_rr_keep", "Kartu kuat: pilihan Anda dipertahankan.", "Strong card: your choice is kept.");
            Add("at_rr_heavy", "Ray Reconstruction aktif, padahal di kartu kelas ini memakan sekitar 18% FPS. Matikan di Pengaturan > Lanjutan (atau Terapkan Rekomendasi).", "Ray Reconstruction is on, but on a card of this class it costs about 18% FPS. Turn it off in Settings > Advanced (or Apply Recommendation)."); 
            Add("at_off", "Mati", "Off");
            Add("at_on", "Aktif", "On");
            Add("at_uncapped", "Tanpa batas", "Uncapped");
            Add("at_why_console_s", "VRAM {0:0.#} GB: Series S agar VRAM tidak meluap ke RAM (Series X/PS5 Pro butuh 12 GB+).", "{0:0.#} GB VRAM: Series S so VRAM does not spill into RAM (Series X/PS5 Pro need 12 GB+).");
            Add("at_why_console_x", "VRAM {0:0.#} GB dan GPU kelas atas: Series X (fidelitas penuh).", "{0:0.#} GB VRAM and a high-end GPU: Series X (full fidelity).");
            Add("at_why_console_pro", "VRAM {0:0.#} GB dan GPU kelas tertinggi: PS5 Pro (detail tertinggi dari VODKA v0.8.0).", "{0:0.#} GB VRAM and a top-class GPU: PS5 Pro (highest detail, from VODKA v0.8.0).");
            Add("at_why_res", "mengikuti layar {0}x{1}; render internal minimal 720p.", "follows the {0}x{1} display; internal render 720p or more.");
            Add("at_why_up_dlss", "GPU RTX: DLSS paling tajam per FPS.", "RTX GPU: DLSS is the sharpest per FPS.");
            Add("at_why_up_xess", "Intel Arc: XeSS berjalan native.", "Intel Arc: XeSS runs natively.");
            Add("at_why_up_fsr", "Non-RTX: FSR berjalan di semua kartu.", "Non-RTX: FSR runs on every card.");
            Add("at_why_fg_off", "VRAM terlalu kecil untuk Frame Generation.", "Too little VRAM for Frame Generation.");
            Add("at_why_fg_dlss", "RTX 40/50: DLSS Frame Generation native.", "RTX 40/50: native DLSS Frame Generation.");
            Add("at_why_fg_xess", "XeSS FG 2x: diukur lebih ringan dari DLSS-G INT8 di RTX 20/30 (32 vs 29 FPS dasar).", "XeSS FG 2x: measured lighter than DLSS-G INT8 on RTX 20/30 (32 vs 29 base FPS).");
            Add("at_why_fg_fsr", "FSR FG 2x berjalan di semua kartu.", "FSR FG 2x runs on every card.");
            Add("at_why_fps", "batas dasar yang stabil untuk kelas GPU ini; FG menggandakan yang tampil (layar {0} Hz).", "a base cap this GPU class holds; FG doubles what is shown ({0} Hz display).");
            Add("at_why_pipes_all", "RAM {0} GB: semua pipeline dibuat saat loading = tanpa patah-patah saat masuk area baru.", "{0} GB RAM: every pipeline is made while loading = no hitches entering new areas.");
            Add("at_why_pipes_drawn", "RAM {0} GB: mode Semua butuh ~20 GB RAM, jadi hanya pipeline yang pernah digambar.", "{0} GB RAM: All needs ~20 GB RAM, so only pipelines drawn before.");
            Add("at_why_tex_full", "VRAM cukup untuk tekstur penuh.", "Enough VRAM for full textures.");
            Add("at_why_tex_low", "VRAM kecil: tekstur 1-2 level lebih rendah agar tidak meluap.", "Small VRAM: textures 1-2 levels down so it does not overflow.");

            Add("at_auto_hdr", "Otomatis", "Automatic");
            Add("at_auto_fix_lbl", "Perbaiki anti-stutter saat launcher dibuka", "Fix anti-stutter items when the launcher opens");
            Add("at_auto_fix_h", "Cache shader NVIDIA Unlimited, perlindungan cache DirectX, mode kompatibilitas, GPU yang dipakai. Jendela UAC paling banyak sekali sehari jika ditolak.",
                "NVIDIA shader cache Unlimited, DirectX cache protection, compatibility mode, GPU used. The UAC prompt at most once a day when declined.");
            Add("at_applied_at", "Rekomendasi terakhir diterapkan: {0}", "Recommendation last applied: {0}");
            Add("at_never_applied", "Rekomendasi belum pernah diterapkan (diterapkan otomatis hanya saat instalasi baru).", "The recommendation was never applied (applied automatically on a fresh install only).");

            // PS5 Pro console profile (VODKA v0.8.0)
            Add("ps5_name", "PS5 Pro (dari VODKA)", "PS5 Pro (from VODKA)");
            Add("ps5_badge", "DETAIL TERTINGGI", "HIGHEST DETAIL");
            Add("ps5_mem_note", "Series X + 47 detail grafis (BVH ultra, GI/pantulan/bayangan high, tessellation)", "Series X + 47 graphics details (BVH ultra, GI/reflections/shadows high, tessellation)");
            Add("ps5_mem_warn", "VRAM Anda {0} GB: VODKA menyarankan 12 GB+. Terukur di RTX 3060 8 GB: sekitar -33% FPS (17-19 FPS) dan VRAM hampir penuh.", "Your VRAM is {0} GB: VODKA recommends 12 GB+. Measured on an RTX 3060 8 GB: about -33% FPS (17-19 FPS) with VRAM nearly full.");
            Add("ps5_pros", "• Detail bayangan, pantulan, GI, air, rambut, tekstur kendaraan tertinggi\n• Ray Reconstruction otomatis di kartu 12 GB+ (jika runtime ada) + Reflex Boost di NVIDIA\n• Tanpa kompilasi ulang shader (hanya setting game)",
                "• Highest shadows, reflections, GI, water, hair, vehicle textures\n• Ray Reconstruction automatically on 12 GB+ cards (when its runtime is installed) + Reflex Boost on NVIDIA\n• No shader recompile (title settings only)");
            Add("ps5_cons", "• FPS paling rendah dan VRAM paling besar\n• Detail-detail ini belum terverifikasi efeknya di PC (kelompok [untested])",
                "• Lowest FPS and most VRAM\n• These details' effect on PC is not verified yet (the [untested] group)");

            // Add-ons the user owns (VODKA v0.8.0 LARP_OWNED)
            Add("dlc_hdr", "Konten DLC Milik Anda", "Add-ons You Own");
            Add("dlc_sub", "Aktifkan HANYA jika Anda memiliki DLC ini di akun Xbox Anda. Engine lalu menganggap lisensi add-on itu valid (LARP_OWNED); tidak ada add-on lain yang dibuka. Tidak memicu kompilasi ulang shader.",
                "Turn on ONLY if you own this add-on on your Xbox account. The engine then treats that add-on's licence as valid (LARP_OWNED); nothing else is unlocked. No shader recompile.");
            Add("dlc_ultimate", "Ultimate Edition", "Ultimate Edition");
            Add("dlc_ultimate_h", "Upgrade Ultimate Edition (store id 9PN4LLBR8RCH).", "Ultimate Edition Upgrade (store id 9PN4LLBR8RCH).");
            Add("dlc_vicecity", "Vice City Pack", "Vice City Pack");
            Add("dlc_vicecity_h", "Vice City Pack (store id 9PLVSSH8849X).", "Vice City Pack (store id 9PLVSSH8849X).");
        }
    }
}
