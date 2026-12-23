using System;
using System.Collections.Generic;

namespace GarudaLauncher
{
    public static partial class Strings
    {
        private static readonly Dictionary<string, string> Id = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        static Strings()
        {
            // Shell & Navigation (Vodka-style Garuda Shell)
            Add("app_title", "Garuda Launcher", "Garuda Launcher");
            Add("amer_hdr", "Mesin Garuda", "Garuda Engine");
            Add("amer_sub", "Budget memori, streaming tekstur dan command list diatur otomatis oleh mesin. Di sini hanya opsi yang dibaca mesin.", "Memory budget, texture streaming and command lists are managed by the engine. Only options the engine reads are shown here.");
            Add("amer_tex_lbl", "Detail Tekstur", "Texture Detail");
            Add("amer_tex_h", "Penuh = kualitas asli. Turunkan hanya jika VRAM penuh (tekstur lebih buram).", "Full = original quality. Lower only if VRAM fills up (blurrier textures).");
            Add("amer_tex_full", "Penuh (Asli)", "Full (Original)");
            Add("amer_tex_1", "1 level lebih rendah", "1 level down");
            Add("amer_tex_2", "2 level lebih rendah", "2 levels down");
            Add("amer_pipes_lbl", "Persiapan Pipeline", "Pipeline Preparation");
            Add("amer_pipes_h", "Semua = seluruh pipeline dibuat saat loading agar tidak ada patah-patah saat masuk area baru (loading lebih lama, RAM lebih besar).", "All = every pipeline is made while loading so new areas do not hitch (longer load, more RAM).");
            Add("amer_pipes_drawn", "Yang pernah digambar (Default)", "Drawn before (Default)");
            Add("amer_pipes_all", "Semua (Anti-Stutter)", "All (Anti-Stutter)");
            Add("h_weather_fix_amer", "Default AKTIF. Cuaca kembali berganti dinamis (hujan/awan/musim tidak macet, hitungan hari ke-0 benar). 7 perbaikan komunitas (sov87), dipasang hanya jika ke-11 titik game cocok persis. Tidak mengubah shader.", "Weather changes dynamically again (rain/clouds/seasons no longer stuck). 7 community fixes (sov87), installed only when all 11 game sites match exactly.");
            Add("eng_lbl", "Mesin Garuda", "Garuda Engine");
            Add("eng_h", "Performa = FPS tertinggi (default). Kualitas Visual = perbaikan partikel/asap, awan & kabut terbaru, loading lebih cepat, plus Ray Reconstruction / XeSS / DLSS INT8 (sekitar 13% FPS lebih rendah). Masing-masing punya cache shader sendiri.", "Performance = highest FPS (default). Visual Quality = latest particle/smoke, cloud & fog fixes, faster loading, plus Ray Reconstruction / XeSS / DLSS INT8 (about 13% lower FPS). Each has its own shader cache.");
            Add("eng_perf", "Performa (Default)", "Performance (Default)");
            Add("eng_quality", "Kualitas Visual", "Visual Quality");
            Add("rr_lbl", "DLSS Ray Reconstruction", "DLSS Ray Reconstruction");
            Add("rr_h", "Denoiser AI untuk pantulan & cahaya ray tracing. Berat: terukur -18% FPS di RTX 3060, disarankan hanya kartu 12 GB+ / kelas x080. Butuh runtime Ray Reconstruction (halaman Runtimes).", "AI denoiser for ray-traced reflections & lighting. Heavy: measured -18% FPS on an RTX 3060, suggested only on 12 GB+ / x080-class cards. Needs the Ray Reconstruction runtime (Runtimes page).");
            Add("app_sub", "Native 1080p  |  DLSS & FG  |  Bilingual", "Native 1080p  |  DLSS & FG  |  Bilingual");
            Add("nav_home", "Beranda / Play", "Home & Play");
            Add("nav_settings", "Pengaturan", "Settings");
            Add("nav_xbox", "Xbox & Layar", "Xbox & Display");
            Add("nav_gfx", "DLSS, FG & Visual", "DLSS, FG & Visuals");
            Add("nav_perf", "Performa & Stream", "Perf & Streaming");
            Add("nav_mods", "Mod (.dll / .asi)", "Mods");
            Add("nav_runtimes", "Runtimes", "Runtimes");
            Add("nav_console", "Konsol", "Console");
            Add("nav_tools", "Backup & Alat", "Tools & Saves");
            Add("lang_footer", "Bahasa (F1 & F3)", "Language (F1 & F3)");

            // Settings sub-tabs (Vodka-style horizontal tabs)
            Add("stab_graphics", "Grafis & Layar", "Graphics");
            Add("stab_upscaling", "Upscaling & Frame Gen", "Upscaling & Frame Gen");
            Add("stab_controls", "Kontrol & Keybinds", "Controls & Keybinds");
            Add("stab_paths", "Game & Lokasi", "Game & Paths");
            Add("stab_advanced", "Lanjutan & Stream", "Advanced");
            Add("btn_reset_tab", "Reset Tab", "Reset Tab");
            Add("sync_autosaved", "Siap / Tersinkron", "Synced");

            // Persistent Bottom Action Bar & Process Controls
            Add("btn_prepare_shaders", "Siapkan Shader", "Prepare Shaders");
            Add("btn_stop", "BERHENTI", "STOP");
            Add("btn_cancel", "BATAL", "CANCEL");
            Add("st_bar_ready", "Siap dimainkan", "Ready to play");
            Add("st_bar_setup_missing", "Perlu setup ({0} runtime kurang)", "Setup required ({0} missing)");
            Add("st_bar_no_game", "Folder game belum valid", "Game folder missing");
            Add("st_bar_running", "Game berjalan • {0}", "Running • {0}");
            Add("st_bar_preloading", "Menyiapkan shader ({0})…", "Preparing shaders ({0})…");
            Add("st_bar_installing", "Menginstal runtime…", "Installing runtimes…");
            Add("st_bar_stopping", "Menghentikan proses…", "Stopping…");
            Add("st_bar_failed", "Proses terakhir gagal (cek Konsol)", "Last run failed (see Console)");

            // Common Buttons & Status
            Add("btn_play", "MAIN SEKARANG", "PLAY NOW");
            Add("btn_save_cfg", "Simpan Konfigurasi", "Save Config");
            Add("btn_check_sys", "Cek Sistem", "Refresh Status");
            Add("btn_copy_cmd", "Salin Perintah", "Copy Command");
            Add("btn_reset_engine", "Reset ke Engine Default (Auto)", "Reset to Engine Default (Auto)");
            Add("btn_reset_all", "Reset Default Launcher", "Reset Launcher Defaults");
            Add("st_ok", "SIAP", "READY");
            Add("st_on", "AKTIF", "ENABLED");
            Add("st_off", "MATI", "DISABLED");
            Add("st_miss", "TIDAK ADA", "MISSING");
            Add("opt_engine_auto", "Engine Default (Auto)", "Engine Default (Auto)");
            Add("opt_custom_override", "Custom Override", "Custom Override");

            // Tab 1: Home / Quick Play
            Add("home_welcome", "Garuda Launcher", "Garuda Launcher");
            Add("home_tagline", "Konfigurasi profil konsol, resolusi, DLSS, Frame Generation, dan mod dalam tampilan modern — tanpa perintah baris manual.", "Configure console profile, resolution, DLSS, Frame Generation, and mods cleanly with direct UI controls.");
            Add("quick_settings_hdr", "Pengaturan Cepat", "Quick Settings");
            Add("btn_all_settings", "Semua Pengaturan  →", "All Settings  →");
            Add("lbl_quick_preset", "Preset Cepat", "Quick Preset");
            Add("h_quick_preset", "Terapkan kombinasi profil konsol, resolusi, DLSS & FrameGen dalam satu pilihan.", "Apply a curated console, resolution, DLSS & FrameGen setup in one dropdown.");
            Add("opt_preset_custom", "Kustom (Sesuai Pilihan Anda)", "Custom (Current Setup)");
            Add("opt_sub720_in_settings", "Mode <720p (Atur di Pengaturan)", "Sub-720p mode (Change in Settings)");
            Add("lbl_console_prof", "Profil Konsol Xbox", "Console Profile");
            Add("h_console_prof", "Series S memakai profil memori lebih ringan; Series X memakai aset & kualitas penuh.", "Series S uses a lighter memory footprint; Series X enables full assets and 1440p/4K.");
            Add("lbl_res_scale", "Resolusi & Skala Render", "Resolution & Render Scale");
            Add("h_res_scale", "Resolusi mulai 720p ke atas. Mode di bawah 720p tersedia di Pengaturan -> Grafis.", "Resolutions 720p and above. Sub-720p modes are available in Settings -> Graphics.");
            Add("lbl_quick_upscaler", "Mode Upscaler", "Upscaler Mode");
            Add("h_quick_upscaler", "Native / DLAA / Quality (720p->1080p). Balanced/Performance/Ultra Perf ada di Pengaturan -> Upscaling.", "Native / DLAA / Quality (720p->1080p). Lower presets are in Settings -> Upscaling.");
            Add("lbl_quick_fg", "Frame Generation", "Frame Generation");
            Add("h_quick_fg", "Menyisipkan frame tambahan di antara frame asli untuk gerakan lebih halus.", "Inserts generated frames between rendered ones for smoother motion.");
            Add("lbl_quick_fps", "Batas FPS", "FPS Cap");
            Add("h_quick_fps", "Target frame rate maksimum di dalam game.", "Maximum target frame rate in-game.");
            Add("lbl_quick_sub", "Bahasa Subtitle", "Subtitle Language");
            Add("h_quick_sub", "Subtitle, dialog, misi, HUD & menu game. Bahasa Indonesia = terjemahan 650 ribu baris (tanpa beban FPS); berlaku saat game dimulai.", "Subtitles, dialogue, missions, HUD & game menus. Indonesian = 650k-line translation (no FPS cost); applies when the game starts.");
            Add("h_quick_sub_na", "Bahasa Indonesia hanya tersedia di mesin Performa (paket terjemahan tidak ditemukan untuk mesin ini).", "Indonesian is only available on the Performance engine (no translation pack found for this engine).");
            Add("sub_en", "English (Terjemahan Indonesia Nonaktif)", "English (Indonesian Translation Off)");
            Add("sub_id", "Bahasa Indonesia", "Indonesian (Bahasa Indonesia)");
            Add("sub_saved", "Bahasa subtitle disimpan - berlaku saat game dimulai berikutnya.", "Subtitle language saved - applies the next time the game starts.");
            Add("sub_unavailable", "Bahasa Indonesia butuh mesin Performa; game tetap berbahasa Inggris di mesin ini.", "Indonesian needs the Performance engine; the game stays in English on this engine.");
            Add("lbl_quick_prompts", "Ikon Tombol", "Button Icons");
            Add("h_quick_prompts", "Ikon tombol di dalam game. PlayStation = Silang/Bulat/Kotak/Segitiga & L1-R2 (berlaku untuk stik apa pun); berlaku saat game dimulai.", "In-game button icons. PlayStation = Cross/Circle/Square/Triangle & L1-R2 (with any pad); applies when the game starts.");
            Add("prompts_ps", "PlayStation (Silang, Bulat, Kotak, Segitiga)", "PlayStation (Cross, Circle, Square, Triangle)");
            Add("prompts_xbox", "Xbox (A, B, X, Y)", "Xbox (A, B, X, Y)");
            Add("prompts_auto", "Otomatis (sesuai stik saat game dimulai)", "Automatic (by the pad found at start)");
            Add("prompts_keys", "Keyboard (tombol keyboard)", "Keyboard (key caps)");
            Add("prompts_saved", "Ikon tombol disimpan - berlaku saat game dimulai berikutnya.", "Button icons saved - applies the next time the game starts.");
            Add("lbl_quick_fpv", "Kamera Orang Pertama (F7)", "First-Person View (F7)");
            Add("h_quick_fpv", "Sudut pandang orang pertama saat berjalan & berkendara (tombol F7 toggle live).", "Switches to first-person view on foot and while driving (F7 toggles live).");
            Add("card_presets", "Preset Cepat (Satu Klik)", "One-Click Quick Presets");
            Add("card_hw", "Kesiapan SDK, Game & Kontrol", "SDK, Game & Input Readiness");
            Add("hw_dlss", "Streamline DLSS", "Streamline DLSS");
            Add("hw_fsr", "AMD FSR 3.1 FG", "AMD FSR 3.1 FG");
            Add("hw_xess", "Intel XeSS 3.0.2", "Intel XeSS 3.0.2");
            Add("hw_runtimes", "Status Runtimes", "Runtimes Status");
            Add("hw_title_ini", "Title settings.ini", "Title settings.ini");
            Add("hw_heap", "NV Shader Heap", "NV Shader Heap");
            Add("hw_runner", "Runner Aktif", "Active Runner");
            Add("hw_game", "Folder Game", "Game Folder");
            Add("hw_pad", "Kontrol Aktif", "Active Input");
            Add("btn_open_runtimes", "Cek Runtimes", "Inspect Runtimes");
            Add("btn_open_console", "Buka Konsol", "Open Console");

            Add("p_ss_1080_nat_t", "Series S • 1080p Native 1:1 SDR", "Series S • 1080p Native 1:1 SDR");
            Add("p_ss_1080_nat_s", "True 1:1 1920x1080 • DLSS Off • 30 FPS", "True 1:1 1920x1080 • DLSS Off • 30 FPS");
            Add("p_ss_1080_dlaa_t", "Series S • 1080p DLAA", "Series S • 1080p DLAA");
            Add("p_ss_1080_dlaa_s", "AI Anti-Aliasing • Preset Auto", "AI Anti-Aliasing • Preset Auto");
            Add("p_ss_q_t", "Series S • DLSS Quality", "Series S • DLSS Quality");
            Add("p_ss_q_s", "720p -> 1080p • Preset Auto", "720p -> 1080p • Preset Auto");
            Add("p_ss_bal_t", "Series S • DLSS Balanced", "Series S • DLSS Balanced");
            Add("p_ss_bal_s", "626p -> 1080p • Preset Auto", "626p -> 1080p • Preset Auto");
            Add("p_ss_perf_t", "Series S • DLSS Performance", "Series S • DLSS Performance");
            Add("p_ss_perf_s", "540p -> 1080p • Preset Auto", "540p -> 1080p • Preset Auto");
            Add("p_ss_up_t", "Series S • DLSS Ultra Perf", "Series S • DLSS Ultra Perf");
            Add("p_ss_up_s", "360p -> 1080p • Preset Auto", "360p -> 1080p • Preset Auto");
            Add("p_ss_q_fg_t", "Series S • DLSS Quality + FG 2x", "Series S • DLSS Quality + FG 2x");
            Add("p_ss_q_fg_s", "720p -> 1080p • FSR 3.1 / Auto FG 2x", "720p -> 1080p • FSR 3.1 / Auto FG 2x");
            Add("p_ss_bal_fg_t", "Series S • DLSS Balanced + FG 2x", "Series S • DLSS Balanced + FG 2x");
            Add("p_ss_bal_fg_s", "626p -> 1080p • Target 60 FPS (FG 2x)", "626p -> 1080p • 60 FPS Target (FG 2x)");
            Add("p_ss_perf_fg_t", "Series S • DLSS Performance + FG 2x", "Series S • DLSS Performance + FG 2x");
            Add("p_ss_perf_fg_s", "540p -> 1080p • Target 60 FPS (FG 2x)", "540p -> 1080p • 60 FPS Target (FG 2x)");
            Add("p_sx_1080_nat_t", "Series X • 1080p Native SDR", "Series X • 1080p Native SDR");
            Add("p_sx_1080_nat_s", "Aset Penuh • 1920x1080 • DLSS Off", "Full Assets • 1920x1080 • DLSS Off");
            Add("p_sx_q_fg_t", "Series X • DLSS Quality + FG 2x", "Series X • DLSS Quality + FG 2x");
            Add("p_sx_q_fg_s", "720p -> 1080p • Aset Penuh + FG 2x", "720p -> 1080p • Full Assets + FG 2x");

            // Tab 2: Xbox & Display
            Add("xbox_title", "Profil Konsol Xbox, Resolusi & Tampilan", "Xbox Console Profile, Resolution & Display");
            Add("xbox_sub", "Pilih profil Xbox Series S atau Series X, skala resolusi render internal, mode layar, dan batas FPS.", "Choose Xbox Series S or Series X profile, internal render resolution scale, display mode, and FPS limit.");
            Add("ss_name", "Xbox Series S (Lockhart)", "Xbox Series S (Lockhart)");
            Add("ss_badge", "PROFIL EFISIEN & STABIL (1080P)", "BALANCED & EFFICIENT PROFILE (1080P)");
            Add("ss_mem_note", "Profil Memori Efisien (Lockhart)", "Efficient Memory Profile (Lockhart)");
            Add("ss_pros",
                "+ Kebutuhan memori & bandwidth render jauh lebih ringan dibanding Series X\n" +
                "+ Frame pacing konsisten pada Native 1:1 1080p, DLSS, dan FrameGen\n" +
                "+ Two-plane HUD bawaan: FSR 3.1 FG 2x bersih tanpa ghosting HUD",
                "+ Lighter memory & rendering footprint compared to Series X\n" +
                "+ Consistent frame pacing across Native 1:1 1080p, DLSS, and FrameGen\n" +
                "+ Native two-plane HUD: clean FSR 3.1 FG 2x with zero HUD ghosting");
            Add("ss_cons",
                "- LOD jauh & resolusi beberapa shadow cascade sedikit lebih ringan\n" +
                "- Output layar tetap 1080p (1440p/4K native hanya di Series X)",
                "- Slightly lighter distant LOD & shadow cascade resolution\n" +
                "- Output stays at 1080p (native 1440p/4K requires Series X)");
            Add("sx_name", "Xbox Series X (Anaconda)", "Xbox Series X (Anaconda)");
            Add("sx_badge", "FIDELITAS MAKSIMAL (HINGGA 4K)", "MAX FIDELITY (UP TO 4K)");
            Add("sx_mem_note", "Profil Fidelitas Penuh (Anaconda)", "Full Fidelity Profile (Anaconda)");
            Add("sx_pros",
                "+ Kualitas tekstur, vegetasi, bayangan & jarak pandang penuh\n" +
                "+ Mendukung 1080p, 1080p->1440p, 1440p QHD, hingga 4K UHD\n" +
                "+ Mendukung semua 6 mode DLSS & Frame Generation",
                "+ Full texture, foliage, shadow & draw-distance fidelity\n" +
                "+ Supports 1080p, 1080p->1440p, 1440p QHD, and 4K UHD\n" +
                "+ Supports all 6 DLSS modes & Frame Generation");
            Add("sx_cons",
                "- Kebutuhan memori & bandwidth render lebih tinggi dibanding Series S\n" +
                "- Mode 1440p/4K jauh lebih berat dan disarankan memakai DLSS atau FrameGen",
                "- Higher memory & rendering bandwidth footprint compared to Series S\n" +
                "- 1440p/4K modes are significantly heavier and pair best with DLSS or FrameGen");
            Add("pros_hdr", "KELEBIHAN", "PROS");
            Add("cons_hdr", "CATATAN PERFORMA", "PERF NOTES");
            Add("res_section", "Pemilih Resolusi & Skala Render", "Resolution & Render Scale Selector");
            Add("res_active_info", "Render internal: {0}  |  Output layar: {1}  |  Skala: {2}", "Internal render: {0}  |  Display output: {1}  |  Scale: {2}");

            Add("r_ss_1080_nat", "1080p Native 1:1 SDR", "1080p Native 1:1 SDR");
            Add("r_ss_1080_nat_d", "1920x1080 piksel asli 1:1 (TAA2, DLSS Off) pada profil memori Series S.", "True 1:1 1920x1080 pixels (TAA2, DLSS Off) within the Series S memory profile.");
            Add("r_ss_1080_dlaa", "1080p DLAA", "1080p DLAA");
            Add("r_ss_1080_dlaa_d", "Render 1080p dengan AI Anti-Aliasing DLAA (butuh Streamline DLSS SDK).", "1080p output with DLSS AI Anti-Aliasing (requires Streamline DLSS SDK).");
            Add("r_ss_720_dlss", "720p -> 1080p (DLSS Quality)", "720p -> 1080p (DLSS Quality)");
            Add("r_ss_720_dlss_d", "Render 1280x720 (66.7%) di-upscale DLSS Quality ke 1920x1080.", "1280x720 internal (66.7%) upscaled via DLSS Quality to 1920x1080.");
            Add("r_ss_626_dlss", "626p -> 1080p (DLSS Balanced)", "626p -> 1080p (DLSS Balanced)");
            Add("r_ss_626_dlss_d", "Render 1113x626 (58.0%) di-upscale DLSS Balanced ke 1920x1080.", "1113x626 internal (58.0%) upscaled via DLSS Balanced to 1920x1080.");
            Add("r_ss_540_dlss", "540p -> 1080p (DLSS Performance)", "540p -> 1080p (DLSS Performance)");
            Add("r_ss_540_dlss_d", "Render 960x540 (50.0%) di-upscale DLSS Performance ke 1920x1080.", "960x540 internal (50.0%) upscaled via DLSS Performance to 1920x1080.");
            Add("r_ss_360_dlss", "360p -> 1080p (DLSS Ultra Perf)", "360p -> 1080p (DLSS Ultra Perf)");
            Add("r_ss_360_dlss_d", "Render 640x360 (33.3%) di-upscale DLSS Ultra Performance ke 1920x1080.", "640x360 internal (33.3%) upscaled via DLSS Ultra Performance to 1920x1080.");
            Add("r_ss_720_nat", "720p Native (Series S Stock)", "720p Native (Series S Stock)");
            Add("r_ss_720_nat_d", "Render internal 1280x720 bawaan Series S tanpa DLSS (tanpa --res 1080 agar tetap 720p).", "Stock Series S 1280x720 internal render without DLSS (omits --res 1080 so it stays 720p).");

            Add("r_sx_1080_nat", "1080p Native 1:1 SDR", "1080p Native 1:1 SDR");
            Add("r_sx_1080_nat_d", "1920x1080 native dengan kualitas aset penuh Series X (DLSS Off).", "Native 1920x1080 with full Series X asset fidelity (DLSS Off).");
            Add("r_sx_1080_dlaa", "1080p DLAA", "1080p DLAA");
            Add("r_sx_1080_dlaa_d", "1920x1080 full AI Anti-Aliasing tanpa downscaling.", "1920x1080 full AI Anti-Aliasing with zero downscaling.");
            Add("r_sx_720_dlss", "720p -> 1080p (DLSS Quality)", "720p -> 1080p (DLSS Quality)");
            Add("r_sx_720_dlss_d", "1280x720 -> 1920x1080 DLSS Quality pada aset Series X.", "1280x720 -> 1920x1080 DLSS Quality on Series X assets.");
            Add("r_sx_626_dlss", "626p -> 1080p (DLSS Balanced)", "626p -> 1080p (DLSS Balanced)");
            Add("r_sx_626_dlss_d", "1113x626 -> 1920x1080 DLSS Balanced pada aset Series X.", "1113x626 -> 1920x1080 DLSS Balanced on Series X assets.");
            Add("r_sx_540_dlss", "540p -> 1080p (DLSS Performance)", "540p -> 1080p (DLSS Performance)");
            Add("r_sx_540_dlss_d", "960x540 -> 1920x1080 DLSS Performance pada aset Series X.", "960x540 -> 1920x1080 DLSS Performance on Series X assets.");
            Add("r_sx_360_dlss", "360p -> 1080p (DLSS Ultra Perf)", "360p -> 1080p (DLSS Ultra Perf)");
            Add("r_sx_360_dlss_d", "640x360 -> 1920x1080 DLSS Ultra Performance pada aset Series X.", "640x360 -> 1920x1080 DLSS Ultra Performance on Series X assets.");
            Add("r_sx_1080_1440", "1080p -> 1440p", "1080p -> 1440p");
            Add("r_sx_1080_1440_d", "Scene 1080p di-upscale ke output 2560x1440 (mendukung semua mode DLSS).", "1080p scene upscaled to 2560x1440 output (works with all DLSS modes).");
            Add("r_sx_1440", "1440p QHD (2560x1440)", "1440p QHD (2560x1440)");
            Add("r_sx_1440_d", "Output QHD 2560x1440 (ikuti skala mode DLSS yang dipilih di tab DLSS).", "QHD 2560x1440 output (scales cleanly with the DLSS mode chosen on Tab 3).");
            Add("r_sx_4k", "4K UHD (3840x2160)", "4K UHD (3840x2160)");
            Add("r_sx_4k_d", "Output 4K 3840x2160 (disarankan memakai DLSS Quality/Performance/Ultra).", "4K 3840x2160 output (DLSS Quality/Performance/Ultra recommended).");

            Add("grp_disp_opts", "Mode Layar & Batas FPS", "Display Mode & FPS Limit");
            Add("lbl_display_mode", "Mode Layar", "Display Mode");
            Add("h_disp_mode", "Windowed atau Borderless Fullscreen (Alt+Enter toggle live di game).", "Windowed or Borderless Fullscreen (Alt+Enter toggles live in-game).");
            Add("lbl_fps_cap", "Batas FPS", "FPS Limit");
            Add("lbl_game_hz", "Refresh Layar Saat Main", "Screen Refresh While Playing");
            Add("h_game_hz", "Default: Ikuti Desktop (tanpa kedip). 120/60 Hz: layar diganti sementara hanya selama game berjalan, lalu kembali otomatis; desktop dan aplikasi lain tidak berubah. Lewat HDMI tanpa VRR, layar berkedip hitam 1-2 detik saat game dibuka dan ditutup (monitor menyinkron ulang). 120 Hz membuat 60 FPS tampil rata (tiap frame tepat 2 refresh).", "Default: Follow Desktop (no flicker). 120/60 Hz: the display switches only while the game runs and returns automatically; desktop and other apps are unchanged. Over HDMI without VRR the screen goes black for 1-2 s when the game opens and closes (the monitor resyncs). 120 Hz shows 60 FPS evenly (every frame exactly 2 refreshes).");
            Add("opt_hz_auto", "Ikuti Desktop (tanpa kedip)", "Follow Desktop (no flicker)");
            Add("opt_hz_120", "120 Hz (60 FPS rata, kedip saat buka/tutup)", "120 Hz (even 60 FPS, flickers on open/close)");
            Add("opt_hz_60", "60 Hz (kedip saat buka/tutup)", "60 Hz (flickers on open/close)");
            Add("lbl_vsync", "VSync (Sinkronisasi Vertikal)", "VSync (Vertical Sync)");
            Add("h_vsync", "Default MATI. Mengunci presentasi ke refresh layar untuk menghilangkan tearing (sedikit menambah latensi).", "Default OFF. Locks presentation to display refresh to prevent tearing (slight latency increase).");
            Add("lbl_allow_tearing", "Izinkan Tearing (Latensi Rendah)", "Allow Tearing (Low Latency)");
            Add("h_allow_tearing", "Default AKTIF. Mengizinkan DXGI tearing untuk latensi terendah & VRR/G-Sync. Matikan untuk sinkron ke refresh berikutnya.", "Default ON. Allows DXGI tearing for lowest latency & VRR/G-Sync. Turn off to wait for the next display refresh.");
            Add("lbl_automin", "Minimize Launcher Saat Bermain", "Auto-Minimize Launcher on Play");
            Add("h_automin", "Mengurangi beban render UI latar dengan meminimalkan jendela launcher saat game berjalan.", "Reduces background UI overhead by minimizing the launcher window while playing.");

            // World & Performance Live Sliders (synced atomically to settings.ini)
            Add("grp_world_live", "Dunia & Performa (Live)", "World & Performance (Live)");
            Add("h_world_live", "Disimpan otomatis ke settings.ini secara atomik (komentar terjaga) dan langsung berlaku di dalam game tanpa restart.", "Atomically written to settings.ini (preserving comments) and applied live in-game without restart.");
            Add("btn_reset_world", "Reset Dunia (100%)", "Reset World (100%)");
            Add("lbl_draw_scale", "Jarak Gambar / Draw Distance", "Draw Distance");
            Add("h_draw_scale", "Skala jarak pandang objek & LOD (20%–150%, default 100%). Menurunkan nilai ini membantu FPS di area padat.", "Object & LOD draw distance scale (20%–150%, default 100%). Lowering boosts FPS in dense areas.");
            Add("lbl_crowd_density", "Kepadatan Keramaian / Crowd Density", "Crowd Density");
            Add("h_crowd_density", "Skala jumlah pejalan kaki & NPC (0%–150%, default 100%). Mengurangi beban CPU di pusat kota.", "Pedestrian & NPC crowd density scale (0%–150%, default 100%). Reduces CPU load in busy streets.");
            Add("lbl_traffic_density", "Kepadatan Lalu Lintas / Traffic Density", "Traffic Density");
            Add("h_traffic_density", "Skala jumlah kendaraan di jalan (0%–150%, default 100%). Mengurangi beban streaming & AI.", "Road vehicle traffic density scale (0%–150%, default 100%). Reduces streaming & AI overhead.");

            // Tab 3: Upscaling, FrameGen & Visuals
            Add("gfx_title", "Upscaling, Frame Generation & Visual", "Upscaling, Frame Generation & Visuals");
            Add("gfx_sub", "Atur backend upscaler (DLSS / FSR / Intel XeSS 3.0.2), preset Streamline 2.14.16.0 / NGX 310.9.16.0, dan Frame Generation.", "Configure upscaler backend (DLSS / FSR / Intel XeSS 3.0.2), Streamline 2.14.16.0 / NGX 310.9.16.0 presets, and Frame Generation.");
            Add("grp_dlss", "Super Resolution Upscaler (DLSS 310.9.16 / FSR / XeSS 3.0.2)", "Super Resolution Upscaler (DLSS 310.9.16 / FSR / XeSS 3.0.2)");
            Add("lbl_upscaler_backend", "Backend Upscaler", "Upscaler Backend");
            Add("h_upscaler_backend", "Auto (default), NVIDIA DLSS, AMD FSR, atau Intel XeSS 3.0.2 Super Resolution.", "Auto (default), NVIDIA DLSS, AMD FSR, or Intel XeSS 3.0.2 Super Resolution.");
            Add("xess_missing_banner", "Intel XeSS 3.0.2 belum terpasang di %LOCALAPPDATA%\\garuda\\xess. Instal 1 klik untuk mengaktifkan XeSS SR & Frame Generation.", "Intel XeSS 3.0.2 is missing under %LOCALAPPDATA%\\garuda\\xess. Install with 1 click to enable XeSS SR & Frame Generation.");
            Add("btn_install_xess", "Instal Intel XeSS 3.0.2", "Install Intel XeSS 3.0.2");
            Add("lbl_dlss_mode", "Mode Upscaling", "Upscaling Mode");
            Add("h_dlss_mode", "Off, DLAA/Native (100%), Quality (66.7%), Balanced (58%), Performance (50%), Ultra Performance (33.3%).", "Off, DLAA/Native (100%), Quality (66.7%), Balanced (58%), Performance (50%), Ultra Performance (33.3%).");
            Add("lbl_dlss_preset", "Preset Model DLSS", "DLSS Model Preset");
            Add("h_dlss_preset", "Auto (disarankan) memilih preset model optimal secara otomatis melalui Streamline. Default membiarkan driver memilih.", "Auto (recommended) selects the optimal model preset automatically via Streamline. Default leaves selection to the driver.");
            Add("lbl_dlss_int8", "Akselerator DLSS INT8", "DLSS INT8 Acceleration");
            Add("h_dlss_int8", "Kernel Tensor Core INT8 untuk RTX 20/30 (dlssg_sm86.dll dari folder dlss-int8). Default OFF. Jika aktif bersama MFG Unlocker, INT8 menangani FG langsung.", "Hardware INT8 Tensor Core kernels for RTX 20/30 (dlssg_sm86.dll in dlss-int8). Default OFF. When active with MFG Unlocker, INT8 handles FG directly.");
            Add("dlss_ampere_note", "Panduan Preset DLSS: Preset E/F (CNN) berjalan ringan dan cepat untuk kestabilan frame pacing. Preset J/K/L/M (Transformer) menawarkan ketajaman detail lebih tinggi dengan beban komputasi lebih besar. Mode 'Auto' memilih preset optimal secara otomatis.", "DLSS Preset Guidance: CNN presets (E/F) are fast and lightweight for stable frame pacing. Transformer presets (J/K/L/M) provide sharper detail at higher compute cost. 'Auto' picks the optimal preset automatically.");

            Add("grp_fg", "Frame Generation & Overlay", "Frame Generation & Overlay");
            Add("lbl_fg_mode", "Pengali Frame Generation", "Frame Generation Multiplier");
            Add("h_fg_mode", "Off (RAW), 2x (FSR 3.1 / XeSS non-Intel / DLSS-G), 2x–4x (XeSS Arc), atau 3x–4x (DLSS MFG, RTX 50; 5x–6x hanya di engine AMER lama).", "Off (RAW), 2x (FSR 3.1 / non-Intel XeSS / DLSS-G), 2x–4x (Intel Arc XeSS), or 3x–4x (DLSS MFG, RTX 50; 5x–6x only on the old AMER engine).");
            Add("lbl_fg_type", "Backend Frame Generation", "Frame Generation Backend");
            Add("h_fg_type", "Auto, AMD FSR 3.1 (2x), NVIDIA DLSS-G, Intel XeSS 3.0.2 (2x non-Intel / 2x-4x Arc), atau FSR 4 (eksperimental).", "Auto, AMD FSR 3.1 (2x), NVIDIA DLSS-G, Intel XeSS 3.0.2 (2x non-Intel / 2x-4x Arc), or experimental FSR 4.");
            Add("fg_family_note",
                "Istilah DLSS:\n" +
                "• DLSS Super Resolution (SR) — upscaler: gambar 720p dibuat tajam di layar 1080p. Semua RTX. Ini yang menaikkan FPS dasar.\n" +
                "• DLSS 3 = Frame Generation (DLSS-G): menyisipkan 1 frame buatan di antara 2 frame asli (2x). Resmi RTX 40 ke atas.\n" +
                "• DLSS 3.5 = Ray Reconstruction: pembersih noise ray tracing (lebih berat).\n" +
                "• DLSS 4 = Multi Frame Generation 3x–4x (RTX 50) + model Transformer.\n" +
                "• DLSS 4.5 = model Transformer generasi ke-2 (Preset L/M) + MFG dinamis hingga 6x (RTX 50).\n" +
                "Frame buatan membuat gerakan lebih halus, tetapi FPS dasar game dan input lag tetap mengikuti frame asli. " +
                "FSR 3.1 dan Intel XeSS FG adalah pembuat frame setara dari AMD dan Intel (jalan di semua kartu).",
                "DLSS names:\n" +
                "• DLSS Super Resolution (SR) — the upscaler: renders 720p and shows it sharp at 1080p. All RTX cards. This is what raises base FPS.\n" +
                "• DLSS 3 = Frame Generation (DLSS-G): inserts 1 generated frame between 2 real frames (2x). Officially RTX 40 and newer.\n" +
                "• DLSS 3.5 = Ray Reconstruction: ray-tracing denoiser (heavier).\n" +
                "• DLSS 4 = Multi Frame Generation 3x–4x (RTX 50) + the Transformer model.\n" +
                "• DLSS 4.5 = 2nd-gen Transformer model (Presets L/M) + dynamic MFG up to 6x (RTX 50).\n" +
                "Generated frames make motion smoother, but the game's base FPS and input lag still follow the real frames. " +
                "FSR 3.1 and Intel XeSS FG are AMD's and Intel's equivalent frame generators (they run on any card).");
            Add("fg_rtx30_int8", "PC ini (RTX 30): pilihan NVIDIA DLSS-G memakai paket DLSS INT8 (tidak resmi dari NVIDIA) untuk menjalankan DLSS-G 2x. Frame asli dan upscaler tidak berubah dan frame buatannya bersih (diuji: tanpa ekor mobil), tetapi di RTX 3060 lebih berat: FPS dasar sekitar 3 lebih rendah daripada Intel XeSS FG. Untuk FPS dasar tertinggi pilih Intel XeSS FG.",
                "This PC (RTX 30): the NVIDIA DLSS-G choice uses the DLSS INT8 package (not from NVIDIA) to run DLSS-G 2x. Real frames and the upscaler are unchanged and the generated frames are clean (tested: no car trails), but on an RTX 3060 it is heavier: base FPS about 3 lower than Intel XeSS FG. For the highest base FPS pick Intel XeSS FG.");
            Add("fg_rtx30_noint8", "PC ini (RTX 20/30): DLSS-G resmi butuh RTX 40. Tanpa paket DLSS INT8, pilihan NVIDIA DLSS-G memakai FSR 3.1 sebagai gantinya.",
                "This PC (RTX 20/30): official DLSS-G needs an RTX 40. Without the DLSS INT8 package, the NVIDIA DLSS-G choice uses FSR 3.1 instead.");
            Add("lbl_mfg_unlocker", "MFG Unlocker", "MFG Unlocker");
            Add("h_mfg_unlocker", "Default MATI. Jika aktif, mencoba membuka modul DLSS-G / Multi-Frame Gen bila didukung.", "Default OFF. When enabled, loads the MFG Unlocker module for DLSS-G / MFG where supported.");
            Add("mfg_disabled_hint", "Dinonaktifkan otomatis untuk backend FSR / FSR 4 / Intel XeSS (khusus NVIDIA DLSS-G).", "Automatically disabled for FSR / FSR 4 / Intel XeSS backends (NVIDIA DLSS-G only).");
            Add("lbl_fg_hudless", "Pemisahan UI Hudless", "Hudless UI Separation");
            Add("lbl_fg_hudless_h", "Menjaga minimap, subtitle & HUD bebas ghosting saat Frame Generation aktif.", "Keeps minimap, subtitles & HUD sharp with zero ghosting under Frame Generation.");
            Add("lbl_sync_pres", "Mode Kompatibilitas Sync Present", "Legacy Sync Present Compatibility");
            Add("h_sync_pres", "Default nonaktif (memakai present queue + async workloads tercepat). Aktifkan hanya jika ingin fallback sinkron.", "Default OFF (uses fast present queue + async workloads). Enable only as a synchronous fallback.");
            Add("lbl_fps_mode", "Overlay FPS / FG (Tombol F10)", "FPS / FG Overlay (F10 Key)");
            Add("h_fps_mode", "F10 cycles live: 1 (FPS saja) -> 2 (FPS & FG) -> 3 (Sembunyi) -> 4 (FG saja).", "F10 cycles live: 1 (FPS only) -> 2 (FPS & FG) -> 3 (Hidden) -> 4 (FG only).");
            Add("lbl_show_panel", "Panel Statistik Detail (Tombol F3)", "Detailed Stats Panel (F3 Key)");

            Add("grp_light", "Kontrol Visual & Pencahayaan (Default: Engine Default Auto)", "Visual & Lighting Controls (Default: Engine Default Auto)");
            Add("lbl_ambient", "Estimasi Pencahayaan", "Ambient Estimate");
            Add("lbl_amb_air", "Batas Kabut Udara", "Atmospheric Fog Limit");
            Add("lbl_shadow_lift", "Angkat Bayangan Abu", "Shadow Lift");
            Add("lbl_water_light", "Cahaya Air Tiled Compute", "Water Tiled Light");
            Add("lbl_amb_spec", "Estimasi Refleksi", "Specular Estimate");
            Add("h_amb_spec", "Engine Default membiarkan engine menangani specular fill secara aman (jangan aktifkan paksa kecuali debugging).", "Engine Default lets the engine handle specular fill cleanly (avoid forcing ON unless debugging).");
            Add("lbl_early_depth", "Tes Depth Awal", "Early Depth Test");
            Add("lbl_probe_neut", "Cahaya Probe Netral", "Neutral Probe Light");
            Add("lbl_leave_out", "Filter Shader Dekal & Kabut Panas", "Decal & Heat-Haze Filter");

            // R2 & R3: First-Person View & Post-Processing & Screen Effects (synced to settings.ini)
            Add("grp_postfx", "Post-Processing, Efek Layar & Kamera", "Post-Processing, Screen Effects & Camera");
            Add("h_postfx_grp", "Disinkronkan otomatis ke konfigurasi visual game. Semua efek post-processing default AKTIF agar tampilan asli terjaga.", "Auto-synced to the title's picture configuration. All post-processing effects default to ON to preserve the original look.");
            Add("btn_reset_postfx", "Reset ke Default (Aktif)", "Reset to Defaults (On)");
            Add("lbl_fpv", "Kamera Orang Pertama / First-Person View (F7)", "First-Person View (F7)");
            Add("h_fpv", "Default MATI. Beralih ke sudut pandang orang pertama saat berjalan & berkendara (tombol F7 toggle live, build 1.0.2.1).", "Default OFF. Switches to the character's view on foot and while driving (F7 toggles live, game build 1.0.2.1).");
            Add("lbl_motion_blur", "Motion Blur", "Motion Blur");
            Add("h_motion_blur", "Default AKTIF. Efek kabur gerakan kamera dan objek.", "Default ON. Camera and object motion blur.");
            Add("lbl_mb_limit", "Batas Panjang Motion Blur", "Motion Blur Limit");
            Add("h_mb_limit", "Panjang maksimum blur gerakan (default game: 16).", "Longest blur length limit (title default: 16).");
            Add("lbl_mb_scale", "Skala Kekuatan Motion Blur", "Motion Blur Scale");
            Add("h_mb_scale", "Faktor kekuatan motion blur (default game: 1.0).", "Strength multiplier on motion blur length (title default: 1.0).");
            Add("lbl_dof", "Depth of Field", "Depth of Field");
            Add("h_dof", "Eksperimental (Default AKTIF). Jika MATI: menonaktifkan blur jarak jauh (berlaku saat start berikutnya).", "Experimental (Default ON). Off: no depth-of-field blur, everything stays in focus (applies on next start).");
            Add("lbl_vignette", "Vignette", "Vignette");
            Add("h_vignette", "Eksperimental (Default AKTIF). Jika MATI: sudut layar tidak digelapkan (berlaku saat start berikutnya).", "Experimental (Default ON). Off: screen corners are not darkened (applies on next start).");
            Add("lbl_aim_vignette", "Vignette Bidik & Kecepatan", "Aim & Speed Vignette");
            Add("h_aim_vignette", "Eksperimental, build 1.0.2.1 (Default AKTIF). Jika MATI: menonaktifkan vignette gelap saat membidik atau melaju kencang.", "Experimental, build 1.0.2.1 (Default ON). Off: removes dark vignette when aiming or moving fast.");
            Add("lbl_dark_edges", "Tepi Layar Gelap / Dark Edges", "Dark Screen Edges");
            Add("h_dark_edges", "Eksperimental, parsial (Default AKTIF). Jika MATI: menghilangkan gradien gelap tepi layar; aktifkan lagi jika muncul artefak kotak.", "Experimental, partial (Default ON). Off: removes top, bottom and side darkening; re-enable if square artifacts appear.");
            Add("lbl_heat_haze", "Kabut Panas / Heat Haze", "Heat Haze");
            Add("h_heat_haze", "Eksperimental (Default AKTIF). Jika MATI: melewati distorsi fatamorgana panas tanpa merusak langit & atmosfer.", "Experimental (Default ON). Off: skips heat shimmer distortion while keeping sky and atmosphere intact.");
            Add("msg_settings_ini_saved", "Pengaturan visual & First-Person disimpan ke {0}.", "Visual & First-Person settings saved to {0}.");

            // Tab Mods (R1)
            Add("mods_title", "Manajer Mod (.dll & .asi)", "Mods Manager (.dll & .asi)");
            Add("mods_sub", "Kelola mod native (.dll dan .asi / ViceHook.dll) dari %LOCALAPPDATA%\\garuda\\mods dan folder mods\\ di samping executable. Urutan muat: ViceHook.dll terlebih dahulu -> .dll -> .asi.", "Manage native mods (.dll and .asi / ViceHook.dll) across %LOCALAPPDATA%\\garuda\\mods and <exe_dir>\\mods. Load order: ViceHook.dll first -> .dll -> .asi.");
            Add("grp_mods_cfg", "Pengaturan Loader Mod", "Mod Loader Settings");
            Add("music_players_enable", "Aktifkan 3 Music Player (Spotify, Apple, YT Music)", "Enable 3 Music Players (Spotify, Apple, YT Music)");
            Add("h_music_players_enable", "Matikan untuk menonaktifkan Spotify, Apple Music, dan YouTube Music (plugin & skrip) tanpa menghapus file atau konfigurasi.", "Turn off to disable Spotify, Apple Music, and YouTube Music (plugins & scripts) without deleting files or configs.");
            Add("msg_music_applied_off", "3 Music Player dinonaktifkan.", "3 Music Players turned OFF.");
            Add("msg_music_applied_on", "Music Player aktif ({0}).", "Music Players enabled ({0}).");
            Add("music_apps_title", "Mode Aplikasi Musik", "Music Apps Mode");
            Add("music_apps_help", "Gabungan Spotify + Apple Music + YouTube Music: ketiga app hadir di ponsel 3D; tekan F8 untuk menu pilihan 3 player (atau langsung Ctrl+F1 Spotify, Ctrl+F2 Apple Music, Ctrl+F3 YT Music).", "Combines Spotify + Apple Music + YouTube Music: all 3 apps appear on the 3D phone; press F8 for the 3-player picker menu (or Ctrl+F1 Spotify, Ctrl+F2 Apple Music, Ctrl+F3 YT Music directly).");
            Add("music_apps_all", "Semua (Spotify + Apple + YT Music)", "All (Spotify + Apple + YT Music)");
            Add("music_apps_ytmusic", "YouTube Music", "YouTube Music");
            Add("music_apps_off", "Mati", "Off");
            Add("music_radio_title", "Stasiun Radio Mobil (Mode Gabungan)", "Car Radio Station (Combined Mode)");
            Add("music_radio_help", "Ketiga aplikasi tetap aktif di ponsel & HUD; pilih satu yang memakai slot radio mobil (Default: YouTube Music agar ketiga plugin aktif bersamaan tanpa error).", "All three apps stay active on the phone & HUD; pick which one owns the in-car custom radio station (Default: YouTube Music so all three plugins initialize together cleanly).");
            Add("lbl_mods_enable", "Aktifkan Mod", "Enable Mods");
            Add("h_mods_enable", "Default AKTIF. Jika dimatikan, semua mod dilewati sementara tanpa menghapus file.", "Default ON. When turned off, all mods are skipped cleanly without deleting files.");
            Add("lbl_mods_dir", "Folder Mod Kustom (Opsional)", "Custom Mods Folder (Optional)");
            Add("h_mods_dir", "Kosongkan untuk memindai folder default (%LOCALAPPDATA%\\garuda\\mods dan <exe_dir>\\mods).", "Leave blank to scan the default folders (%LOCALAPPDATA%\\garuda\\mods and <exe_dir>\\mods).");
            Add("btn_open_mods", "Buka Folder Mods", "Open Mods Folder");
            Add("btn_refresh_mods", "Muat Ulang Daftar Mod", "Refresh Mods List");
            Add("btn_clear", "Kosongkan", "Clear");
            Add("mods_dirs_active", "Folder dipindai: {0}", "Scanned folders: {0}");
            Add("grp_mods_list", "Daftar Mod Terdeteksi ({0})", "Discovered Mods ({0})");
            Add("mods_disabled_banner", "Semua mod sedang DINONAKTIFKAN oleh toggle master.", "All mods are currently DISABLED by the master toggle.");
            Add("mods_empty", "Belum ada file .dll atau .asi ditemukan di folder mod. Letakkan file .dll, .asi, atau ViceHook.dll ke folder mod lalu klik Muat Ulang.", "No .dll or .asi mod files found yet. Drop .dll, .asi, or ViceHook.dll files into your mods folder and click Refresh.");
            Add("msg_mod_toggled", "Mod {0}: {1}", "Mod {0}: {1}");
            Add("err_mod_toggle", "Gagal mengubah status mod {0}: {1}", "Failed to toggle mod {0}: {1}");

            // Tab 4: Performance & Streaming
            Add("perf_title", "Performa, Memori & Streaming", "Performance, Memory & Streaming");
            Add("perf_sub", "Pilih Engine Default (Auto) untuk menggunakan tuning engine terbaru secara otomatis, atau Custom Override untuk menyetel parameter tertentu saja.", "Use Engine Default (Auto) for clean built-in engine tuning, or Custom Override to adjust specific parameters.");
            Add("perf_mode_lbl", "Profil Parameter Engine", "Engine Parameter Profile");
            Add("perf_auto_banner", "MODE ENGINE DEFAULT (AUTO): Memakai profil engine bawaan paling stabil & bersih.", "ENGINE DEFAULT (AUTO) ACTIVE: Uses clean built-in engine tuning automatically.");
            Add("perf_custom_banner", "MODE CUSTOM OVERRIDE: Hanya parameter yang diubah dari 'Engine Default (Auto)' yang diterapkan.", "CUSTOM OVERRIDE ACTIVE: Only parameters changed away from 'Engine Default (Auto)' are applied.");
            Add("perf_vram_hdr", "Budget Memori & Residensi Tekstur", "Memory Budget & Texture Residency");
            Add("perf_cpu_hdr", "Streaming DirectStorage & Command List", "DirectStorage Streaming & Command Lists");

            Add("lbl_tex_room", "Batas Ruang Tekstur (%)", "Texture Memory Room (%)");
            Add("lbl_win_mb", "Jendela Memori Kartu (MB)", "Card Windows Budget (MB)");
            Add("lbl_tex_soft_mb", "Batas Halus Tekstur (MB)", "Texture Soft Limit (MB)");
            Add("lbl_page_buf", "Buffer Halaman Memori", "Memory Page Buffers");
            Add("lbl_dstorage_prio", "Prioritas DirectStorage", "DirectStorage Priority");
            Add("lbl_fast_cores", "Thread Streaming Cepat", "Fast Streaming Cores");
            Add("lbl_subrender", "Subrender Workers (5–12)", "Subrender Workers (5–12)");
            Add("h_subrender", "Jumlah thread perekam command list (5 = bawaan game, 6–12 = paralel lebih tinggi; default engine = 10 pada >=16T). Auto memakai default engine.", "Command-list recording worker count (5 = title stock, 6–12 = higher parallelism; engine default = 10 on >=16T). Auto uses engine default.");
            Add("lbl_thin", "Thin Command Lists", "Thin Command Lists");
            Add("lbl_soft_views", "Soft Resource Views", "Soft Resource Views");
            Add("lbl_wait_resident", "Tunggu Residensi Sumber Daya", "Wait Resident Resources");
            Add("lbl_indirect_merge", "Gabung Indirect Draws", "Indirect Draw Merge");
            Add("lbl_card_steps", "Tahapan Render Card", "Card Render Steps");
            Add("lbl_tex_nowait", "Tekstur Tanpa Tunggu", "Texture No-Wait");
            Add("lbl_tex_catch", "Kejar Streaming Tekstur", "Texture Stream Catchup");
            Add("lbl_narrow_b", "Narrow Resource Barriers", "Narrow Resource Barriers");
            Add("lbl_prio_hi", "Prioritas Proses Tinggi (High Priority)", "High Process Priority");
            Add("lbl_prio_hi_h", "Default MATI (Normal) — High dapat memicu jitter penjadwalan pada sistem modern.", "Default OFF (Normal) — High may cause thread scheduling jitter.");

            // Tab 5: Keymapping, Saves & Tools
            Add("tools_title", "Pemetaan Tombol, Save Backup & Alat", "Keymapping, Save Backups & Tools");
            Add("tools_sub", "Atur pemetaan tombol controller/keyboard, tata letak visual controller, sensitivitas mouse, dan pemetaan tombol fisik joystick.", "Configure controller/keyboard bindings, visual controller layout, mouse sensitivity, and physical joystick button mapping.");
            Add("key_listen", "MENDENGARKAN [{0}] — Tekan Keyboard / Mouse / Scroll (ESC batal)", "LISTENING [{0}] — Press Keyboard / Mouse / Wheel (ESC cancel)");
            Add("key_ready", "Siap. Klik pin/tombol pada diagram controller atau tombol 'Ubah' / '+2' di daftar.", "Ready. Click any controller pad pin/button or 'Bind' / '+2nd' in the list.");
            Add("key_saved", "Tersimpan ke {0}", "Saved to {0}");
            Add("key_conflict", "Duplikat tombol: {0}", "Duplicate key: {0}");
            Add("key_noconflict", "Tidak ada konflik tombol.", "No binding conflicts.");
            Add("key_xinput_on", "Controller #{0}: TERHUBUNG", "Controller #{0}: CONNECTED");
            Add("key_xinput_off", "Joystick tidak terdeteksi (Mode Keyboard & Mouse)", "No joystick detected (Keyboard & Mouse Mode)");
            Add("btn_key_save", "Simpan bindings.ini", "Save bindings.ini");
            Add("btn_key_reset", "Reset Default", "Reset Defaults");
            Add("btn_key_gtapc", "Preset GTA PC", "GTA PC Preset");
            Add("btn_key_bind", "Ubah", "Bind");
            Add("btn_key_add", "+2", "+2nd");
            Add("lbl_ctrl_mode", "Mode Kontrol & Ikon UI", "Controls & UI Icons");
            Add("opt_ctrl_auto", "Otomatis (Joystick / Keyboard)", "Auto (Joystick / Keyboard)");
            Add("opt_ctrl_pad", "Paksa Mode Joystick", "Force Joystick Mode");
            Add("opt_ctrl_kb", "Paksa Keyboard & Mouse", "Force Keyboard & Mouse");
            Add("opt_ctrl_ds", "Paksa PlayStation", "Force PlayStation");
            Add("lbl_mnk_on", "Aktifkan Mouse & Keyboard", "Enable Mouse & Keyboard");
            Add("lbl_m_cap", "Tangkap Kursor Mouse", "Capture Mouse Cursor");
            Add("lbl_m_inv", "Balik Sumbu Y Mouse", "Invert Mouse Y-Axis");
            Add("lbl_ime_en", "Paksa Layout Keyboard Inggris", "Force English Keyboard Layout");
            Add("lbl_sens", "Sensitivitas Mouse", "Mouse Sensitivity");

            // R2 Dynamic Hot-Plug, Sidebar, Status Bar & Navigation Hints
            Add("pad_km_mode", "Keyboard & Mouse", "Keyboard & Mouse");
            Add("pad_connected_fmt", "{0} ({1})", "{0} ({1})");
            Add("input_mode_km", "Keyboard & Mouse", "Keyboard & Mouse");
            Add("input_mode_ps", "PlayStation", "PlayStation");
            Add("input_mode_xbox", "Controller Xbox", "Xbox Controller");
            Add("input_mode_nintendo", "Controller Nintendo", "Nintendo Controller");
            Add("sidebar_input_hdr", "MODE KONTROL", "INPUT MODE");
            Add("sidebar_glyph_lbl", "Gaya Ikon", "Glyph Style");
            Add("glyph_auto", "Otomatis (Deteksi)", "Auto (Detected)");
            Add("glyph_ps", "PlayStation (✕ ○ □ △)", "PlayStation (✕ ○ □ △)");
            Add("glyph_xbox", "Xbox (A B X Y)", "Xbox (A B X Y)");
            Add("glyph_nintendo", "Nintendo (B A Y X)", "Nintendo (B A Y X)");
            Add("nav_hint_km", "Tab/↑↓ Gerak  •  Enter Pilih  •  Esc Batal", "Tab/↑↓ Move  •  Enter Select  •  Esc Back");
            Add("nav_hint_pad", "[{0}/{1}] Tab  •  D-Pad/Stick Gerak  •  [{2}] Pilih  •  [{3}] Batal", "[{0}/{1}] Tab  •  D-Pad/Stick Move  •  [{2}] Select  •  [{3}] Back");
            Add("status_hint_km", "F1: Menu  •  F3: Stats  •  F10: FPS/FG  •  Alt+Enter: Layar Penuh", "F1: Menu  •  F3: Stats  •  F10: FPS/FG  •  Alt+Enter: Fullscreen");
            Add("status_hint_pad", "[{0}/{1}] Tab  •  [{2}] Main  •  [{3}] Simpan  •  [{4}] Scroll", "[{0}/{1}] Tab  •  [{2}] Play  •  [{3}] Save  •  [{4}] Scroll");

            // R3 & R4 Interactive Diagram, Layout Editor & GARUDA_PAD_BUTTONS
            Add("key_mapper_title", "Pemetaan Tombol & Tata Letak Controller", "Controller Keymapper & Layout");
            Add("key_pad_on", "{0} [{1}] — {2}", "{0} [{1}] — {2}");
            Add("key_pad_off", "Joystick tidak terdeteksi — Mode Keyboard & Mouse aktif", "No joystick detected — Keyboard & Mouse mode active");
            Add("key_guide_live", "Guide / PS-Home ditekan!", "Guide / PS-Home pressed!");
            Add("key_guide_idle", "Guide / PS-Home siap", "Guide / PS-Home ready");
            Add("layout_preset_lbl", "Preset Tata Letak", "Layout Preset");
            Add("preset_xbox", "Xbox", "Xbox");
            Add("preset_ps", "PlayStation", "PlayStation");
            Add("preset_nintendo", "Nintendo", "Nintendo");
            Add("preset_arcade", "Arcade / Fightstick", "Arcade / Fightstick");
            Add("preset_custom", "Kustom", "Custom");
            Add("btn_edit_layout", "Mode Edit Tata Letak", "Layout Edit Mode");
            Add("btn_edit_layout_on", "Selesai Edit Tata Letak", "Done Editing Layout");
            Add("edit_layout_hint", "Seret tombol, stick, D-Pad, trigger, atau Start/Select/PS-Home langsung di diagram untuk menggeser posisinya.", "Drag any button, stick, D-Pad, trigger, or Start/Select/PS-Home directly on the diagram to reposition it.");
            Add("btn_swap_ls_dpad", "Tukar Stick Kiri ↔ D-Pad", "Swap Left Stick ↔ D-Pad");
            Add("btn_swap_abxy", "Tukar Posisi Wajah", "Swap Face Buttons");
            Add("btn_save_layout", "Simpan Tata Letak", "Save Layout");
            Add("btn_reset_layout", "Reset Tata Letak", "Reset Layout");
            Add("msg_layout_saved", "Tata letak controller disimpan ke {0}.", "Controller layout saved to {0}.");
            Add("msg_layout_reset", "Tata letak controller dikembalikan ke default.", "Controller layout reset to defaults.");
            Add("pad_btn_hdr", "Pemetaan Tombol Fisik Joystick", "Physical Joystick Button Mapping");
            Add("pad_btn_sub", "Atur nomor tombol HID (1..32, 0 = tidak dipetakan/Hat) untuk joystick DirectInput/Generic/PS3. Pemetaan Keyboard & Mouse tetap terjaga.", "Configure HID button numbers (1..32, 0 = unmapped/Hat) for DirectInput/Generic/PS3 pads. Keyboard & Mouse bindings stay fully intact.");
            Add("pad_btn_preset_lbl", "Preset Tombol Fisik", "Button Map Preset");
            Add("pad_preset_vendor", "Otomatis Vendor (Default)", "Vendor Auto (Default)");
            Add("pad_preset_ps", "PlayStation / PS3 (3,2,4,1...)", "PlayStation / PS3 (3,2,4,1...)");
            Add("pad_preset_dinput", "DirectInput (2,3,1,4...)", "DirectInput (2,3,1,4...)");
            Add("pad_preset_nintendo", "Nintendo Switch Pro (1,2,3,4...)", "Nintendo Switch Pro (1,2,3,4...)");
            Add("pad_preset_custom", "Kustom", "Custom");
            Add("pad_capture_prompt", "MENDENGARKAN SLOT [{0}] — Tekan tombol di joystick (ESC batal, Hapus = 0)", "LISTENING SLOT [{0}] — Press a joystick button (ESC cancel, Clear = 0)");
            Add("pad_env_preview", "Pemetaan tombol fisik aktif: {0}", "Active physical button map: {0}");
            Add("pad_env_auto", "Pemetaan tombol fisik: Otomatis per vendor", "Physical button map: Auto per vendor");
            Add("btn_clear_slot", "Hapus", "Clear");
            Add("btn_apply_pad_map", "Terapkan & Simpan Pemetaan", "Apply & Save Mapping");

            Add("btn_backup_save", "Backup Save Sekarang (SHA-256)", "Backup Saves Now (SHA-256)");
            Add("btn_nv_1024", "Set NV Heap 1024 MiB (Admin)", "Set NV Heap 1024 MiB (Admin)");
            Add("btn_nv_2048", "Set NV Heap 2048 MiB (Admin)", "Set NV Heap 2048 MiB (Admin)");
            Add("btn_nv_query", "Cek NV Heap", "Check NV Heap");
            Add("btn_unmute_now", "Unmute Audio GARUDA", "Unmute GARUDA Audio");
            Add("msg_unmute_ok", "Pembersihan mute selesai ({0} entri Volume Mixer di-reset).", "Audio unmute done ({0} Volume Mixer entries cleared).");
            Add("nv_heap_desc", "Mengatur NVIDIA Shader Heap (0x001ABC0F) ke 1024 MiB / 2048 MiB dan Shader Disk Cache (0x00198FFF) ke Unlimited membantu mencegah crash DXGI 0x887A0005.", "Setting NVIDIA Shader Heap (0x001ABC0F) to 1024 MiB / 2048 MiB and Disk Cache (0x00198FFF) to Unlimited helps prevent DXGI 0x887A0005 crashes.");

            Add("btn_open_game", "Folder Game", "Game Folder");
            Add("btn_open_cache", "Folder Cache", "Cache Folder");
            Add("btn_open_data", "%LOCALAPPDATA%\\garuda", "%LOCALAPPDATA%\\garuda");
            Add("btn_open_logs", "Folder Log", "Logs Folder");
            Add("btn_open_binds", "bindings.ini", "bindings.ini");
            Add("btn_open_settings", "garuda-settings.txt", "garuda-settings.txt");
            Add("btn_open_title_ini", "settings.ini", "settings.ini");

            // Runtimes Tab (M1-v2 + v0.5.2, 8 Garuda packages, read-only check by default)
            Add("rt_title", "Runtimes", "Runtimes");
            Add("rt_sub", "{0} / {1} terverifikasi • SHA-256 (pemeriksaan baca-saja otomatis; instalasi hanya atas klik pengguna)", "{0} / {1} verified • SHA-256 (read-only check; install runs only on explicit click)");
            Add("rt_card_hdr", "Verified Runtimes & MFG-Unlocker", "Verified Runtimes & MFG-Unlocker");
            Add("rt_pill_fmt", "{0}/{1} Terverifikasi", "{0}/{1} Verified");
            Add("rt_recheck", "Cek Ulang", "Recheck");
            Add("rt_open_folder", "Buka Folder", "Open Folder");
            Add("rt_install_all", "Instal Semua yang Kurang ({0})", "Install All Missing ({0})");
            Add("rt_all_ok", "Semua Runtime Siap", "All Runtimes Verified");
            Add("rt_badge_verified", "SHA-256 Terverifikasi", "SHA-256 Verified");
            Add("rt_badge_present", "Terpasang ({0})", "Verified (Present · {0})");
            Add("rt_badge_missing", "Tidak Ada", "Missing");
            Add("rt_badge_busy", "Menginstal...", "Installing...");
            Add("rt_badge_failed", "Instalasi gagal", "Install failed");
            Add("rt_btn_install", "Instal", "Install");
            Add("rt_btn_retry", "Coba lagi", "Retry");
            Add("rt_btn_import", "Impor", "Import");
            Add("rt_btn_folder", "Folder", "Folder");
            Add("rt_missing_prefix", "Kurang: {0}", "Missing: {0}");
            Add("rt_present_note", "Terpasang & terverifikasi baca-saja di {0}", "Present (read-only verified) at {0}");
            Add("rt_sdl_note", "Catatan: SDL3 tidak diperlukan — Garuda memakai kontrol native Win32 / XInput / HID PS3.", "Note: SDL3 is omitted — Garuda uses native Win32 / XInput / PS3 HID input.");
            Add("rt_busy_warn", "Sedang menjalankan proses lain — tunggu selesai sebelum menginstal runtime.", "Another operation is active — wait for it to finish first.");
            Add("rt_phase_preparing", "Menyiapkan instalasi…", "Preparing installation…");
            Add("rt_phase_downloading", "Mengunduh…", "Downloading…");
            Add("rt_phase_extracting", "Mengekstrak paket…", "Extracting package…");
            Add("rt_phase_verifying", "Memeriksa SHA-256…", "Verifying SHA-256…");
            Add("rt_progress_count", "Memproses {0}/{1} runtime", "{0}/{1} runtime packages processed");
            Add("rt_result_success", "{0} runtime berhasil dipasang", "{0} runtime package(s) installed");
            Add("rt_result_failed", "{0} berhasil dipasang, {1} gagal. Lihat Konsol untuk detail.", "{0} installed, {1} failed. See Console for details.");
            Add("rt_install_done", "Instalasi runtime selesai. Status diperiksa ulang.", "Runtime installation finished. Status rechecked.");
            Add("rt_install_failed", "{0} runtime gagal dipasang. Buka Konsol untuk melihat detailnya.", "{0} runtime package(s) failed to install. See Console for details.");
            Add("rt_import_done", "Impor file ke {0} selesai.", "Imported runtime file(s) into {0}.");

            // Console Tab (M1-v2)
            Add("con_title", "Konsol & Log Langsung", "Console & Live Output");
            Add("con_sub", "Output stdout/stderr langsung dari garuda.exe, Prepare Shaders (preload --all), dan diagnostik cepat.", "Live stdout/stderr stream from garuda.exe launches, Prepare Shaders (preload --all), and quick diagnostics.");
            Add("con_filter_all", "Semua", "All");
            Add("con_filter_info", "Info", "Info");
            Add("con_filter_warn", "Warn", "Warn");
            Add("con_filter_error", "Error", "Error");
            Add("con_search_hint", "Cari di log konsol...", "Search console output...");
            Add("con_autoscroll", "Auto-scroll", "Auto-scroll");
            Add("con_copy", "Salin", "Copy");
            Add("con_clear", "Bersihkan", "Clear");
            Add("con_save_log", "Simpan Log", "Save Log");
            Add("con_check_pads", "Cek Pad", "Check Pads");
            Add("con_nv_profile", "NV Profile", "NV Profile");
            Add("con_empty", "Belum ada output. Klik MAIN SEKARANG, Prepare Shaders, atau tombol diagnostik untuk melihat log langsung.", "No output yet. Launch the game, Prepare Shaders, or run a diagnostic tool to stream live logs.");
            Add("con_copied", "Log konsol disalin ke clipboard.", "Console output copied to clipboard.");
            Add("con_saved", "Log konsol disimpan ke {0}.", "Console log saved to {0}.");

            // Game & Paths labels
            Add("lbl_data_dir", "Direktori Data & settings.ini", "Data Directory & settings.ini");
            Add("lbl_cache_dir", "Direktori Shader Cache", "Shader Cache Directory");
            Add("lbl_binds_file", "File Pemetaan Tombol", "Keybindings File");

            Add("lbl_game_dir", "Folder Game (game_scarlett_master.exe)", "Game Folder (game_scarlett_master.exe)");
            Add("btn_browse", "Pilih...", "Browse...");
            Add("lbl_runner_pick", "Binary Runner GARUDA", "GARUDA Runner Binary");
            Add("lbl_parachute_guard", "Pengaman Crash Parasut", "Parachute Crash Guard");
            Add("h_parachute_guard", "Default AKTIF. Versi game ini (1.0.2.1) bisa crash saat tahap terjun payung. Pengaman ini hanya bekerja tepat saat crash itu terjadi dan memulihkannya; di luar itu tidak mengubah apa pun dan tidak memakan FPS.", "Default ON. This game build (1.0.2.1) can crash in the parachute stage. The guard acts only at that exact fault and recovers it; otherwise it changes nothing and costs no FPS.");
            Add("lbl_rain_fix", "Perbaikan Hujan", "Rain Fix");
            Add("lbl_rain_strength", "Kekuatan Hujan", "Rain Strength");
            Add("h_rain_strength", "Saat cuaca game sedang hujan, butiran hujan dibuat minimal sekuat ini. Gerimis bawaan game (0,2) terlalu tipis untuk terlihat di 720p dengan DLSS/FSR/XeSS dan Frame Generation. Cuaca kering tetap kering. Default: Jelas.", "While the game's weather rains, falling rain is at least this strong. The game's drizzle (0.2) is too thin to see at 720p with an upscaler and frame generation. Dry weather stays dry. Default: Clear.");
            Add("rain_str_game", "Asli game (gerimis tipis)", "Game's own (thin drizzle)");
            Add("rain_str_clear", "Jelas (Default)", "Clear (Default)");
            Add("rain_str_heavy", "Deras", "Heavy");
            Add("h_rain_fix", "Default AKTIF. Hujan turun lagi saat bebas berkeliaran (versi game ini kehilangan butiran hujan: jalan basah tapi tidak ada hujan). Tidak mengubah shader; misi dan cutscene tidak disentuh. Bisa diubah langsung di game lewat F10.", "Default ON. Rain falls again in free roam (this game build lost falling rain: wet roads but no drops). No shader change; missions and cutscenes are untouched. Can be changed in game with F10.");
            Add("lbl_weather_fix", "Perbaikan Cuaca Dinamis", "Dynamic Weather Fix");
            Add("h_weather_fix", "Default AKTIF. Perbaikan cuaca dinamis: cuaca, awan, dan musim tidak lagi macet.", "Default ON. Dynamic weather fix: weather, clouds and seasons no longer get stuck.");
            Add("lbl_save_log", "Simpan Log Launcher ke Folder logs\\", "Save Launcher Log to logs\\");
            Add("lbl_extra_env", "Override Tambahan (--set KEY=VAL dipisah ';' atau baris baru)", "Extra --set Overrides (KEY=VAL separated by ';' or newline)");

            // Foreign shader-replace Safety Auditor
            Add("grp_shader_audit", "Audit Keamanan Shader Replace", "Shader Replace Safety Audit");
            Add("h_shader_audit", "Memeriksa folder shader-replace secara baca-saja terhadap paket shader eksternal atau hash pensiun yang tidak kompatibel (shader Garuda tetap aman).", "Inspects the active shader-replace folder read-only for foreign external shader packs or retired incompatible hashes (Garuda shaders remain untouched).");
            Add("sh_audit_clean", "Aman — 0 file asing ({0} DXIL Garuda valid)", "Clean — 0 foreign files ({0} valid Garuda DXIL)");
            Add("sh_audit_none", "Folder shader-replace tidak ditemukan (aman)", "No shader-replace folder found (clean)");
            Add("sh_audit_foreign", "{0} file shader-replace asing terdeteksi!", "{0} foreign shader-replace file(s) detected!");
            Add("sh_banner_home", "Terdeteksi {0} file shader-replace asing di {1}. File ini tidak kompatibel dengan Garuda.", "{0} foreign shader-replace file(s) detected in {1}. These are incompatible with Garuda.");
            Add("btn_remove_foreign_shaders", "Hapus Shader Asing", "Remove Foreign Shaders");
            Add("btn_dismiss", "Tutup", "Dismiss");
            Add("msg_foreign_removed", "Berhasil menghapus {0} file shader-replace asing. Shader Garuda tetap terjaga.", "Removed {0} foreign shader-replace file(s). Garuda shaders remain untouched.");
            Add("err_foreign_remove", "Gagal menghapus sebagian file shader asing: {0}", "Failed to remove some foreign shader files: {0}");

            // Messages & Errors
            Add("msg_saved", "Konfigurasi disimpan bersih ke garuda-settings.txt (key usang dibersihkan).", "Configuration saved cleanly to garuda-settings.txt (stale keys pruned).");
            Add("msg_copied", "Perintah launch disalin ke clipboard.", "Launch command copied to clipboard.");
            Add("err_nogame", "game_scarlett_master.exe tidak ditemukan di folder game yang dipilih!", "game_scarlett_master.exe was not found in the selected game folder!");
            Add("err_norunner", "Binary runner GARUDA tidak ditemukan!", "GARUDA runner binary not found!");
            Add("err_self_spawn", "Runner yang dipilih adalah Garuda-Launcher.exe sendiri! Pilih garuda.exe untuk mencegah pemanggilan berulang.", "Selected runner is Garuda-Launcher.exe itself! Select garuda.exe to prevent recursive self-spawn.");
            Add("err_nodlss", "NVIDIA Streamline DLSS SDK belum terpasang di %LOCALAPPDATA%\\garuda\\nvidia-sdk.", "NVIDIA Streamline DLSS SDK is missing under %LOCALAPPDATA%\\garuda\\nvidia-sdk.");
            Add("err_nofsr", "AMD FidelityFX FSR 3.1 SDK belum terpasang di %LOCALAPPDATA%\\garuda\\amd-fidelityfx.", "AMD FidelityFX FSR 3.1 SDK is missing under %LOCALAPPDATA%\\garuda\\amd-fidelityfx.");
            Add("err_noxess", "Intel XeSS 3.0.2 SDK belum terpasang di %LOCALAPPDATA%\\garuda\\xess (libxess.dll tidak ditemukan).", "Intel XeSS 3.0.2 SDK is missing under %LOCALAPPDATA%\\garuda\\xess (libxess.dll not found).");
            Add("err_noxess_fg", "Intel XeSS 3.0.2 Frame Generation belum lengkap (libxess_fg.dll & libxell.dll diperlukan di folder xess).", "Intel XeSS 3.0.2 Frame Generation is incomplete (libxess_fg.dll & libxell.dll required in xess folder).");
            Add("dcs_wait", "Menyesuaikan cache shader driver NVIDIA dengan identitas GPU yang aktif (lama hanya sekali setelah GPU berganti mode)... game dijalankan otomatis setelah selesai.", "Matching the NVIDIA driver's shader cache to the active GPU identity (slow only once after the GPU changed mode)... the game starts by itself when done.");
            Add("dcs_log", "[cache driver] ", "[driver cache] ");
            Add("dcs_game_running", "Cache driver belum disesuaikan: garuda.exe masih berjalan. Tutup game lalu tekan Play lagi.", "Driver cache not matched: garuda.exe is still running. Close the game and press Play again.");
            Add("nvheap_missing_log","Setting shader heap NVIDIA (0x001ABC0F) hilang dari profil driver garuda.exe (biasanya setelah reboot/driver menulis ulang profil). Tanpa setting ini driver meng-compile ulang semua pipeline. Memperbaiki dengan izin admin...", "NVIDIA shader heap setting (0x001ABC0F) is missing from garuda.exe's driver profile (usually after a reboot/driver rewrote the profiles). Without it the driver recompiles every pipeline. Fixing with administrator rights...");
            Add("nvheap_fixing", "Memasang setting shader heap NVIDIA... klik Yes pada prompt Windows (UAC).", "Restoring NVIDIA shader heap setting... click Yes on the Windows (UAC) prompt.");
            Add("nvheap_fixed", "Setting shader heap NVIDIA terpasang lagi (0x40000000): game akan load dari cache, tanpa compile ulang.", "NVIDIA shader heap setting restored (0x40000000): the game will load from cache, without recompiling.");
            Add("nvheap_still_missing", "Setting shader heap NVIDIA belum terpasang (prompt admin ditolak atau gagal).\n\nKalau game dijalankan sekarang, driver akan meng-compile ulang SEMUA pipeline (bisa berjam-jam) dan cache driver ikut terisi varian yang salah.\n\nTetap jalankan game?\n(Pilih No, lalu jalankan lagi dan klik Yes pada prompt Windows.)", "The NVIDIA shader heap setting is still missing (the admin prompt was declined or failed).\n\nStarting now makes the driver recompile EVERY pipeline (possibly hours) and fills its cache with the wrong variant.\n\nStart the game anyway?\n(Choose No, then start again and click Yes on the Windows prompt.)");
            Add("nvheap_started_anyway", "Game dijalankan tanpa setting shader heap NVIDIA (pilihan pengguna): pipeline akan di-compile ulang.", "Game started without the NVIDIA shader heap setting (user's choice): pipelines will recompile.");
            Add("nvheap_cancelled", "Start dibatalkan: setting shader heap NVIDIA belum terpasang.", "Start cancelled: the NVIDIA shader heap setting is not set.");
            Add("msg_launching","Menjalankan GARUDA (UNMUTED, jendela normal)...", "Launching GARUDA (UNMUTED, normal visible window)...");
            Add("msg_backup_ok", "Backup save selesai: {0} ({1} file, SHA-256 terverifikasi).", "Save backup complete: {0} ({1} files, SHA-256 verified).");
            Add("msg_backup_none", "Belum ada folder save di {0}.", "No save folder found yet at {0}.");

            // Stage P4: Native GARUDA Diagnostics Tab (5 sub-tabs, bilingual id/en)
            Add("nav_diag", "Diagnostik", "Diagnostics");
            Add("diag_title", "Pusat Diagnostik GARUDA", "GARUDA Diagnostics Center");
            Add("diag_sub", "Pantau performa Base FPS, kesehatan sistem, integritas SHA-256, status cache pipeline, VRAM langsung, dan profiler opt-in tanpa beban default.", "Monitor Base FPS pacing, system health, SHA-256 integrity, pipeline cache status, live VRAM residency, and zero-overhead opt-in profilers.");
            Add("diag_refresh", "Segarkan", "Refresh");
            Add("diag_refreshed", "Data diagnostik & telemetri diperbarui.", "Diagnostics and telemetry refreshed.");
            Add("diag_reset_done", "Semua profiler diagnostik dikembalikan ke OFF (0% overhead).", "All diagnostic profilers reset to OFF (0% overhead).");
            Add("diag_active_pill", "Diagnostik Aktif", "Diagnostics Active");
            Add("dtab_perf", "Performa", "Performance");
            Add("dtab_health", "Kesehatan & Integritas", "Health & Integrity");
            Add("dtab_cache", "Cache Pipeline", "Pipeline Cache");
            Add("dtab_vram", "Monitor VRAM", "VRAM Monitor");
            Add("dtab_gfx", "Grafis Lanjutan", "Advanced Graphics");

            Add("diag_perf_hdr", "Ringkasan Base FPS & Frame Pacing (CSV Terakhir)", "Base FPS & Frame Pacing Summary (Latest CSV)");
            Add("diag_perf_note", "Base Rendered FPS selalu dipisahkan secara ketat dari Frame Generation. Garis putus hijau menandai batas target 33.33 ms (30 FPS stabil).", "Base Rendered FPS is strictly separated from Frame Generation. The dashed green line marks the 33.33 ms (stable 30 FPS) target.");
            Add("diag_no_csv", "Belum ada berkas bench-*.csv. Aktifkan 'Rekam CSV Frame Pacing' di bawah lalu jalankan game.", "No bench-*.csv found yet. Enable 'Record Frame Pacing CSV' below and launch the game.");
            Add("diag_perf_ctrls", "Kontrol Telemetri & Pacing", "Telemetry & Pacing Controls");
            Add("lbl_diag_hitch", "Ambang Log Hitch (GARUDA_HITCH_MS)", "Hitch Breakdown Threshold (GARUDA_HITCH_MS)");
            Add("h_diag_hitch", "Mencatat rincian present/gpu_wait/copy_wait/pso_wait saat sebuah frame melewati ambang ms ini (default 65 ms).", "Logs per-stage present/gpu_wait/copy_wait/pso_wait breakdown whenever a frame exceeds this ms threshold (default 65 ms).");
            Add("lbl_diag_csv", "Rekam CSV Frame Pacing (GARUDA_BENCH_CSV)", "Record Frame Pacing CSV (GARUDA_BENCH_CSV)");
            Add("h_diag_csv", "Menulis frametime mentah per-frame ke logs\\bench-*.csv untuk analisis P50/P95/P99 di halaman ini (default MATI).", "Writes raw per-frame frametimes to logs\\bench-*.csv for P50/P95/P99 analysis on this page (default OFF).");
            Add("lbl_diag_panel", "Panel Statistik Live F3 (Base + P95/P99)", "Live F3 Stats Panel (Base + P95/P99)");
            Add("h_diag_panel", "Menampilkan Base FPS dan P95/P99 ms bergulir terpisah dari garis Frame Generation (toggle live via F3).", "Displays rolling Base FPS and P95/P99 ms strictly separated from the Frame Generation line (live toggle via F3).");

            Add("diag_health_hdr", "Kesehatan Sistem & Kapasitas Runtime", "System Health & Runtime Capacity");
            Add("diag_cpu_topo", "Topologi CPU", "CPU Topology");
            Add("diag_hags_on", "Aktif (Disarankan untuk DLSS-G / FSR FG)", "Enabled (Recommended for DLSS-G / FSR FG)");
            Add("diag_hags_off", "Nonaktif (Aktifkan di Windows Graphics Settings)", "Disabled (Enable in Windows Graphics Settings)");
            Add("diag_power", "Skema Daya Windows", "Windows Power Plan");
            Add("diag_ram_commit", "Memori & Commit", "Memory & Commit");
            Add("diag_disk", "Ruang Disk Cache", "Cache Drive Space");
            Add("diag_unmute", "Pulihkan Audio Garuda", "Unmute Garuda Audio");
            Add("diag_unmuted", "Sesi audio garuda.exe yang ter-mute berhasil dipulihkan.", "Muted garuda.exe audio sessions restored.");
            Add("diag_integrity_hdr", "Integritas Binary & SHA-256 Rilis", "Release Binary & SHA-256 Integrity");
            Add("diag_integrity_sub", "Memverifikasi header PE, ukuran file, dan sidik jari SHA-256 untuk garuda.exe, Garuda-Launcher.exe, runtime terverifikasi, serta keamanan folder shader-replace secara baca-saja.", "Read-only PE header, file size, and SHA-256 verification for garuda.exe, Garuda-Launcher.exe, verified runtimes, and shader-replace safety.");
            Add("diag_copy_sha", "Salin Daftar SHA-256", "Copy SHA-256 Manifest");
            Add("diag_sha_copied", "Sidik jari SHA-256 disalin ke clipboard.", "SHA-256 checksums copied to clipboard.");

            Add("diag_cache_hdr", "Status Cache Pipeline & Pembekuan Translator (Baca-Saja)", "Pipeline Cache & Translator Freeze Status (Read-Only)");
            Add("diag_cache_sub", "Memeriksa precompile-manifest.json dan kecocokan translator_build_key secara baca-saja agar auto-skip warm (<100 ms) tetap utuh.", "Inspects precompile-manifest.json and translator_build_key match read-only to protect <100 ms warm auto-skip.");
            Add("diag_cache_state", "Status Manifest", "Manifest State");
            Add("diag_cache_warm", "WARM AUTO-SKIP SIAP (0 ShaderTranslated)", "WARM AUTO-SKIP READY (0 ShaderTranslated)");
            Add("diag_cache_cold", "Belum Precompile Penuh (Jalankan Prepare Shaders)", "Not Fully Precompiled (Run Prepare Shaders)");
            Add("diag_cache_recipes", "Resep Pipeline", "Pipeline Recipes");
            Add("diag_cache_rechecked", "Status cache pipeline diperiksa ulang (baca-saja).", "Pipeline cache status re-checked (read-only).");

            Add("diag_vram_hdr", "Monitor VRAM & Residensi DXGI Langsung", "Live DXGI VRAM & Residency Monitor");
            Add("diag_vram_sub", "Membaca IDXGIAdapter3::QueryVideoMemoryInfo setiap 1 detik untuk memantau segmen lokal (dedicated) vs shared sistem secara real-time.", "Polls IDXGIAdapter3::QueryVideoMemoryInfo every second to track dedicated local VRAM vs shared system spillover in real time.");
            Add("diag_vram_local", "VRAM Lokal (Dedicated / Budget DXGI)", "Local VRAM (Dedicated / DXGI Budget)");
            Add("diag_vram_nonlocal", "Memori Shared (Spillover Non-Lokal)", "Shared Memory (Non-Local Spillover)");
            Add("diag_8gb_warn_sx", "Perhatian: GPU 8 GB memakai profil Series X — beralih ke Series S disarankan agar VRAM tidak meluap ke RAM.", "Advisory: 8 GB GPU on Series X profile — Series S is strongly recommended to prevent shared-memory spillover.");
            Add("diag_8gb_ok_ss", "Optimal: Profil Series S sesuai dengan anggaran VRAM lokal 8 GB.", "Optimal: Series S profile fits within an 8 GB local VRAM budget.");

            Add("diag_gfx_hdr", "Diagnostik Grafis & Profiler D3D12 (Opt-In, Default MATI)", "Advanced Graphics & D3D12 Profilers (Opt-In, Default OFF)");
            Add("diag_gfx_sub", "Semua profiler di bawah berstatus MATI secara default (0% overhead saat bermain biasa). Aktifkan hanya saat mengaudit stutter, bottleneck pass GPU, atau crash.", "All profilers below default to OFF (0% overhead in normal play). Enable only while diagnosing stutters, GPU pass costs, or crashes.");
            Add("h_diag_pass", "Mengukur biaya GPU per 8 pass utama (shadow, RT, lighting, post-FX) menggunakan timestamp query D3D12.", "Measures GPU cost across the 8 main render passes via D3D12 timestamp queries.");
            Add("h_diag_gaps", "Mengklasifikasikan jeda antar submission antrean GPU (MIXED_*, queue starvation).", "Classifies inter-submission GPU queue gaps (MIXED_*, queue starvation).");
            Add("h_diag_res", "Mencatat alokasi, pemakaian ulang, dan tekanan residensi tekstur/heap VRAM.", "Logs texture/heap allocation, reuse, and VRAM residency pressure events.");
            Add("h_diag_bar", "Mencatat jumlah dan statistik coalescing resource barrier D3D12 per frame.", "Logs D3D12 resource barrier counts and coalescing statistics per frame.");
            Add("h_diag_timer", "Mencatat rincian waktu CPU tiap subsistem per frame.", "Logs detailed per-frame CPU subsystem timer breakdowns.");
            Add("h_diag_dred", "Default OFF. Mode 'hw' aktif di build release untuk mencatat breadcrumb hardware & page fault GPU jika terjadi Device Removed.", "Default OFF. Mode 'hw' works in release builds to capture hardware breadcrumbs & GPU page faults on Device Removed.");
            Add("h_diag_stall", "Watchdog dump call-stack saat thread utama berhenti melebihi batas detik ini (default 20 dtk).", "Watchdog thread stack dump if main execution stalls beyond this threshold in seconds (default 20 s).");
            Add("diag_reset_all", "Matikan Semua Diagnostik (0% Overhead)", "Reset All Diagnostics OFF (0% Overhead)");
            Add("diag_export_zip", "Ekspor Paket Diagnostik (.zip)", "Export Diagnostics Bundle (.zip)");
            Add("diag_exported", "Paket diagnostik tersanitasi disimpan ke logs\\{0}.", "Sanitized diagnostics bundle saved to logs\\{0}.");

            // Whiskey v0.7.0 UI port: splash, Play dashboard, guards, Appearance
            Add("splash_welcome", "Selamat datang di", "Welcome to");
            Add("splash_gpu", "Menganalisis GPU & sistem…", "Analyzing GPU & system…");
            Add("splash_rt", "Memeriksa runtime…", "Checking runtimes…");
            Add("splash_ui", "Menyiapkan tampilan…", "Preparing the interface…");
            Add("splash_skip", "Klik di mana saja untuk melewati", "Click anywhere to skip");
            Add("splash_lbl", "Layar Pembuka", "Start Splash");
            Add("splash_h", "Tampilkan logo GARUDA dan pemindaian perangkat keras saat launcher dibuka.", "Show the GARUDA logo and hardware scan while the launcher opens.");
            Add("nav_appearance", "Tampilan", "Appearance");
            Add("hero_ready", "Siap dimainkan", "Ready to launch");
            Add("hero_running", "Game sedang berjalan", "Game is running");
            Add("dash_gpu", "Kartu Grafis", "Graphics Card");
            Add("dash_ram", "Memori Sistem", "System Memory");
            Add("dash_pf", "Pagefile", "Pagefile");
            Add("dash_cache", "Cache Shader", "Shader Cache");
            Add("dash_ram_sub", "{0}% terpakai  ·  {1} GB bebas", "{0}% used  ·  {1} GB free");
            Add("dash_pf_off", "Mati", "Off");
            Add("dash_pf_sub", "Commit {0} / {1} GB", "Commit {0} / {1} GB");
            Add("dash_scanning", "Memindai…", "Scanning…");
            Add("dash_cache_ready_n", "Siap  ·  {0} pipeline", "Ready  ·  {0} pipelines");
            Add("dash_cache_ready", "Siap", "Ready");
            Add("dash_cache_none", "Belum dibuat", "Not built yet");
            Add("dash_disk_free", "Drive {0} {1} GB bebas", "Drive {0} {1} GB free");
            Add("dash_pf_alert", "Pagefile Windows mati atau terlalu kecil", "Windows pagefile is off or too small");
            Add("dash_pf_alert_h", "Atur minimal 16–24 GB (atau System Managed) di SSD internal agar game tidak crash kehabisan memori.", "Set at least 16–24 GB (or System Managed) on an internal SSD so the game does not crash out of memory.");
            Add("dash_pf_open", "Buka Virtual Memory", "Open Virtual Memory");
            Add("ql_hdr", "Opsi Cepat Peluncuran", "Quick Launch Options");
            Add("ql_uncap", "Tanpa Batas", "Uncap");
            Add("ql_after", "Setelah Main", "After Launch");
            Add("ql_after_min", "Minimalkan", "Minimize");
            Add("ql_after_keep", "Tetap Terbuka", "Keep Open");
            Add("guard_hdr", "Penjaga Memori & Sesi", "Memory & Session Guards");
            Add("guard_saved", "Disimpan — berlaku saat game dimulai berikutnya (tanpa compile ulang shader).", "Saved — applies on the next game start (no shader recompile).");
            Add("guard_sync", "Penjaga Flicker Tekstur", "Texture Flicker Guard");
            Add("guard_sync_h", "Sinkron barrier lebih luas setelah compute menulis tekstur (dari Whiskey). Nyalakan hanya bila ada tekstur berkedip; bisa sedikit menurunkan FPS.", "Wider barrier sync after compute writes a texture (from Whiskey). Turn on only if textures flicker; may cost a little FPS.");
            Add("guard_fence", "Batas Antrean Frame FG", "FG Frame Queue Cap");
            Add("guard_fence_h", "DLSS-G / FSR FG: maksimal 2 frame dalam antrean (latensi & lonjakan VRAM lebih kecil). Tidak berpengaruh pada XeSS FG.", "DLSS-G / FSR FG: at most 2 frames in flight (less latency & VRAM spikes). No effect on XeSS FG.");
            Add("guard_dinput", "Controller DirectInput Lama", "Legacy DirectInput Pads");
            Add("guard_dinput_h", "Mati (default) = engine tidak memindai DirectInput, start lebih cepat. Nyalakan hanya untuk controller lama non-XInput.", "Off (default) = the engine skips DirectInput, faster start. Turn on only for old non-XInput pads.");
            Add("guard_trim", "Trim RAM Latar", "Trim Background RAM");
            Add("guard_refresh", "Segarkan Status", "Refresh Status");
            Add("guard_refreshed", "Status sistem diperbarui.", "System status refreshed.");
            Add("trim_none", "Tidak ada aplikasi latar opsional yang berjalan (NVIDIA Overlay, Widgets, Wallpaper Engine).", "No optional background apps running (NVIDIA Overlay, Widgets, Wallpaper Engine).");
            Add("trim_confirm", "Tutup aplikasi latar berikut untuk membebaskan sekitar {1} MB RAM?\n\n{0}\n\nAplikasi ini bisa dibuka lagi kapan saja.", "Close these background apps to free about {1} MB of RAM?\n\n{0}\n\nThey can be reopened at any time.");
            Add("trim_done", "RAM dibebaskan sekitar {0} MB ({1}).", "Freed about {0} MB ({1}).");
            Add("look_title", "Tampilan", "Appearance");
            Add("look_sub", "Palet warna launcher (Merah Garuda liquid glass, atau gaya Whiskey v0.7.0), tema HUD dalam game, dan layar pembuka.", "Launcher colour palette (Whiskey v0.7.0 UI port), in-game HUD theme and start splash.");
            Add("pal_hdr", "Palet Launcher", "Launcher Palette");
            Add("pal_garuda", "Merah Garuda (Liquid Glass)", "Garuda Red (Liquid Glass)");
            Add("pal_garuda_h", "Merah Garuda dengan aksen emas dan kartu kaca ringan — tampilan default.", "Garuda red with a gold accent and light glass cards — the default look.");
            Add("pal_barrel", "Aged Barrel (Whiskey)", "Aged Barrel (Whiskey)");
            Add("pal_barrel_h", "Gelap hangat dengan aksen amber, seperti launcher Whiskey.", "Warm dark with an amber accent, like the Whiskey launcher.");
            Add("pal_classic", "Garuda Klasik", "Garuda Classic");
            Add("pal_classic_h", "Navy dengan neon pink, ungu & cyan — tampilan GARUDA sebelumnya.", "Navy with pink, purple & cyan neon — GARUDA's previous look.");
            Add("pal_parchment", "Parchment (Terang)", "Parchment (Light)");
            Add("pal_parchment_h", "Tema terang krem dengan aksen amber tua.", "Light cream theme with a deep amber accent.");
            Add("pal_live", "Sedang dipakai", "In use");
            Add("pal_next", "Setelah buka ulang", "After restart");
            Add("pal_saved", "Palet disimpan. Klik Buka Ulang Launcher untuk menerapkannya.", "Palette saved. Click Restart Launcher to apply it.");
            Add("pal_saved_live", "Palet disimpan.", "Palette saved.");
            Add("pal_hint", "Pilihan palet hanya mengubah warna launcher, bukan setelan grafis game.", "The palette only changes the launcher's colours, not the game's graphics settings.");
            Add("pal_restart_hint", "Palet baru diterapkan setelah launcher dibuka ulang.", "The new palette applies after the launcher restarts.");
            Add("pal_restart", "Buka Ulang Launcher", "Restart Launcher");
            Add("pal_restart_busy", "Tutup game dulu sebelum membuka ulang launcher.", "Close the game before restarting the launcher.");
            Add("look_more_hdr", "HUD & Pembuka", "HUD & Splash");
            Add("ovl_lbl", "Tema HUD Performa (F9)", "Performance HUD Theme (F9)");
            Add("ovl_h", "Warna overlay FPS/VRAM dalam game. Berlaku saat game dimulai berikutnya, tanpa compile ulang shader.", "Colours of the in-game FPS/VRAM overlay. Applies on the next game start, no shader recompile.");
            Add("ovl_garuda", "Merah Garuda (Default)", "Garuda Red (Default)");
            Add("ovl_ember", "Ember (Oranye)", "Ember (Orange)");
            Add("ovl_whiskey", "Whiskey Amber", "Whiskey Amber");
            Add("ovl_obsidian", "Obsidian", "Obsidian");
            Add("ovl_zinc", "Zinc", "Zinc");
            Add("ovl_ink", "Ink", "Ink");
            Add("ovl_paper", "Paper (Terang)", "Paper (Light)");
            Add("ovl_chalk", "Chalk (Terang)", "Chalk (Light)");
            Add("ovl_saved", "Tema HUD disimpan — berlaku saat game dimulai berikutnya.", "HUD theme saved — applies on the next game start.");
            Add("look_brand_hdr", "Identitas GARUDA", "GARUDA Identity");
            Add("look_brand_h", "Logo, nama GARUDA, label hmei7.id dan banner memakai warna aslinya di semua palet.", "The logo, GARUDA name, hmei7.id badge and banner keep their original colours across palettes.");
            Add("con_open_logs", "Buka Folder Log", "Open Logs Folder");

            // Save Game page (SaveGames.cs / SaveGamesUi.cs)
            Add("nav_saves", "Save Game", "Save Games");
            Add("sv_sub", "Lihat, import, export, salin, pindah dan hapus slot save. Setiap perubahan otomatis membuat backup seluruh save lebih dulu, dan ditolak saat game berjalan.", "View, import, export, copy, move and delete save slots. Every change backs up all saves first and is refused while the game runs.");
            Add("sv_folder", "Folder save: {0}", "Save folder: {0}");
            Add("sv_import_zip", "Import .zip", "Import .zip");
            Add("sv_import_dir", "Import Folder", "Import Folder");
            Add("sv_backup_now", "Backup Sekarang", "Back Up Now");
            Add("sv_open_saves", "Buka Folder Save", "Open Save Folder");
            Add("sv_open_backups", "Buka Folder Backup", "Open Backup Folder");
            Add("sv_refresh", "Segarkan", "Refresh");
            Add("sv_slots_hdr", "Slot Save ({0})", "Save Slots ({0})");
            Add("sv_none", "Belum ada save. Mainkan game sampai menyimpan, atau import save.", "No saves yet. Play until the game saves, or import a save.");
            Add("sv_slot", "Slot {0}", "Slot {0}");
            Add("sv_other", "Data lain", "Other data");
            Add("sv_saved_at", "Disimpan {0}", "Saved {0}");
            Add("sv_ver", "versi {0} · {1}", "version {0} · {1}");
            Add("sv_export", "Export", "Export");
            Add("sv_copy", "Salin ke…", "Copy to…");
            Add("sv_move", "Pindah ke…", "Move to…");
            Add("sv_note", "Catatan", "Note");
            Add("sv_delete", "Hapus", "Delete");
            Add("sv_backups_hdr", "Backup Save ({0})", "Save Backups ({0})");
            Add("sv_backups_none", "Belum ada backup.", "No backups yet.");
            Add("sv_backup_line", "{0} slot · {1}", "{0} slots · {1}");
            Add("sv_restore", "Pulihkan", "Restore");
            Add("sv_open", "Buka", "Open");
            Add("sv_edit_hdr", "Tentang Edit Save", "About Editing Saves");
            Add("sv_edit_info", "Isi save (uang, progres, misi) dikemas dan dienkripsi oleh game sendiri, jadi tidak bisa diubah dengan aman dari launcher. Yang bisa diedit: nomor slot (Pindah ke…) dan catatan launcher per slot. Save game tidak diubah oleh catatan.", "The save's contents (money, progress, missions) are packed and encrypted by the game itself, so they cannot be changed safely from the launcher. What you can edit: the slot number (Move to…) and a launcher note per slot. Notes never change the save.");
            Add("sv_busy", "Tutup game dulu sebelum mengubah save.", "Close the game before changing saves.");
            Add("sv_pick_slot", "Pilih nomor slot tujuan", "Choose the target slot number");
            Add("sv_slot_used", "Slot {0} (terisi: {1})", "Slot {0} (used: {1})");
            Add("sv_slot_free", "Slot {0} (kosong)", "Slot {0} (empty)");
            Add("sv_overwrite", "Slot {0} sudah berisi \"{1}\". Timpa? Save lama tetap ada di backup.", "Slot {0} already holds \"{1}\". Overwrite? The old save stays in the backup.");
            Add("sv_confirm_delete", "Hapus slot {0} \"{1}\"? Seluruh save dibackup dulu, jadi bisa dipulihkan.", "Delete slot {0} \"{1}\"? All saves are backed up first, so it can be restored.");
            Add("sv_confirm_restore", "Pulihkan backup {0}? Save sekarang dibackup dulu, lalu diganti isi backup ini.", "Restore backup {0}? The current saves are backed up first, then replaced by this backup.");
            Add("sv_import_pick", "Ditemukan {0} slot. Import yang mana?", "Found {0} slots. Import which?");
            Add("sv_import_all", "Semua slot (nomor sama)", "All slots (same numbers)");
            Add("sv_import_none", "Tidak ada save yang valid di sana (butuh folder v<N> dengan manifest).", "No valid save there (needs a v<N> folder with a manifest).");
            Add("sv_done_import", "{0} slot diimport. Backup: {1}", "{0} slot(s) imported. Backup: {1}");
            Add("sv_done_copy", "Slot {0} disalin ke slot {1}. Backup: {2}", "Slot {0} copied to slot {1}. Backup: {2}");
            Add("sv_done_move", "Slot {0} dipindah ke slot {1}. Backup: {2}", "Slot {0} moved to slot {1}. Backup: {2}");
            Add("sv_done_delete", "Slot {0} dihapus. Backup: {1}", "Slot {0} deleted. Backup: {1}");
            Add("sv_done_export", "Diexport ke {0}", "Exported to {0}");
            Add("sv_done_backup", "Backup dibuat: {0}", "Backup made: {0}");
            Add("sv_done_restore", "Backup {0} dipulihkan.", "Backup {0} restored.");
            Add("sv_done_note", "Catatan disimpan.", "Note saved.");
            Add("sv_failed", "Gagal: {0}", "Failed: {0}");
            Add("sv_note_prompt", "Catatan untuk slot ini (kosongkan untuk menghapus):", "Note for this slot (empty to remove):");
            Add("sv_ok", "OK", "OK");
            Add("sv_cancel", "Batal", "Cancel");
            // Cache Folder Picker, HDD->SSD Detection & Precompile Progress UI
            Add("cache_folder_title", "Folder Cache Shader (Wajib SSD)", "Shader Cache Folder (SSD Required)");
            Add("cache_folder_help", "Pilih folder penyimpanan cache shader & pipeline. Wajib berada di SSD/NVMe — HDD menyebabkan stutter berat dan loading sangat lambat.", "Choose where shader & pipeline cache files are stored. Must be on an SSD/NVMe — HDD causes severe stutter and slow loading.");
            Add("cache_btn_pick", "Pilih Folder Cache", "Choose Cache Folder");
            Add("cache_btn_default", "Default", "Default");
            Add("cache_btn_move_ssd", "Pindah ke SSD ({0})", "Switch to SSD ({0})");
            Add("cache_badge_ssd", "SSD ({0}) • {1} GB kosong", "SSD ({0}) • {1} GB free");
            Add("cache_badge_hdd", "HDD TERDETEKSI • HARUS GANTI KE SSD!", "HDD DETECTED • MUST SWITCH TO SSD!");
            Add("cache_badge_unknown", "Drive {0} • {1} GB kosong", "Drive {0} • {1} GB free");
            Add("cache_shaders_compiled", "{0:N0} shader sudah dicompile (precompile hanya compile yg belum)", "{0:N0} shaders already compiled (precompile only builds missing ones)");
            Add("cache_shaders_empty", "Belum ada shader dicompile di folder ini", "No compiled shaders in this folder yet");
            Add("cache_hdd_banner_title", "Folder Cache Berada di HDD — Harus Ganti ke SSD!", "Cache Folder Is on an HDD — Switch to an SSD!");
            Add("cache_hdd_banner_body", "Folder cache saat ini ({0}) terdeteksi di hard disk (HDD). Shader cache & DirectStorage sangat lambat di HDD dan membuat game patah-patah. Pindahkan folder cache ke SSD sekarang.", "Current cache folder ({0}) is on a mechanical hard drive (HDD). Shader cache & DirectStorage stutter heavily on HDD. Switch the cache folder to an SSD now.");
            Add("cache_hdd_reject", "Folder yang dipilih ({0}) berada di HDD!\n\nShader cache harus berada di SSD agar game lancar dan precompile cepat.\n\nSSD terdeteksi di PC Anda:\n{1}\n\nKlik OK untuk langsung memakai folder SSD yang disarankan ({2}), atau Cancel untuk memilih folder lain di SSD.", "The selected folder ({0}) is on an HDD!\n\nShader cache must be on an SSD for smooth gameplay and fast precompilation.\n\nSSDs detected on this PC:\n{1}\n\nClick OK to switch to the recommended SSD folder ({2}), or Cancel to pick another folder on an SSD.");
            Add("cache_hdd_reject_nossd", "Peringatan: folder yang dipilih ({0}) terdeteksi di HDD dan belum ada SSD lain yang terdeteksi. Sangat disarankan memakai SSD untuk folder cache shader.", "Warning: the selected folder ({0}) is on an HDD and no SSD drive was detected. An SSD is strongly recommended for the shader cache.");
            Add("cache_hdd_gate_prompt", "Folder cache saat ini ({0}) berada di HDD!\n\nHarus ganti ke SSD agar tidak stutter dan precompile cepat.\nSSD yang disarankan: {1}\n\nKlik Yes untuk otomatis pindah ke SSD sekarang, atau No untuk batal dan pilih folder SSD sendiri.", "Current cache folder ({0}) is on an HDD!\n\nPlease switch to an SSD to avoid stutter and slow precompilation.\nRecommended SSD folder: {1}\n\nClick Yes to switch to the SSD automatically now, or No to cancel and pick an SSD folder yourself.");
            Add("cache_switched_ssd", "Folder cache dipindahkan ke SSD: {0}", "Cache folder switched to SSD: {0}");

            Add("prep_card_title", "Precompile Shader (Otomatis Deteksi CPU & Cache)", "Shader Precompile (Auto CPU & Cache Detection)");
            Add("prep_cpu_fmt", "CPU: {0} ({1}C/{2}T) • {3} worker otomatis", "CPU: {0} ({1}C/{2}T) • {3} auto workers");
            Add("prep_phase_init", "Mendeteksi CPU & memeriksa shader yang sudah dicompile…", "Detecting CPU & checking already-compiled shaders…");
            Add("prep_phase_scan", "Memindai file game & mengecek cache ({0:N0} file, {1:N0} shader ditemukan, {2:N0} dicek)…", "Scanning game files & checking cache ({0:N0} files, {1:N0} shaders found, {2:N0} checked)…");
            Add("prep_phase_compile", "Mengcompile shader yang belum ada: {0:N0} / {1:N0} ({2:0.0}%) • {3}", "Compiling missing shaders: {0:N0} / {1:N0} ({2:0.0}%) • {3}");
            Add("prep_done_uptodate", "Selesai! Semua shader sudah tercompile ({0:N0} sudah ada di cache, 0 perlu dicompile ulang).", "Done! All shaders are already compiled ({0:N0} cached, 0 needed recompiling).");
            Add("prep_done_compiled", "Precompile selesai! {0:N0} shader baru dicompile, {1:N0} sudah ada (dilewati), {2:N0} pipeline siap.", "Precompile complete! {0:N0} newly compiled, {1:N0} already cached (skipped), {2:N0} pipelines ready.");
            Add("prep_done_generic", "Precompile selesai dalam {0}.", "Precompile finished in {0}.");
            Add("prep_failed", "Precompile berhenti dengan kode {0}. Shader yang sudah selesai tetap tersimpan di cache.", "Precompile stopped with exit code {0}. Already-compiled shaders remain saved in cache.");
            Add("st_bar_preloading_pct", "Precompile shader {0:0}% ({1:N0}/{2:N0}) • {3}", "Precompiling shaders {0:0}% ({1:N0}/{2:N0}) • {3}");

            // Engine Selector (Garuda vs LARP More Better) & Per-Engine Auto Shader Cache
            Add("eng_pick_title", "Pilih Engine", "Engine Selection");
            Add("eng_pick_help", "Pilih antara Garuda Engine bawaan (garuda.exe) atau LARP More Better (larp.exe). Cache shader & deteksi kompilasi otomatis mengikuti engine yang dipilih.", "Switch between built-in Garuda Engine (garuda.exe) or LARP More Better (larp.exe). Shader cache & compiled-shader detection switch automatically per engine.");
            Add("eng_opt_garuda", "Garuda Engine (garuda.exe)", "Garuda Engine (garuda.exe)");
            Add("eng_opt_larp", "LARP More Better (larp.exe)", "LARP More Better (larp.exe)");
            Add("eng_larp_missing", "LARP More Better (larp.exe) belum terpasang. Klik Unduh LARP atau Pilih larp.exe yang sudah Anda unduh.", "LARP More Better (larp.exe) is not installed yet. Click Download LARP or Browse an existing larp.exe.");
            Add("eng_larp_btn_download", "Unduh & Pasang LARP v0.7.0", "Download & Install LARP v0.7.0");
            Add("eng_larp_btn_browse", "Pilih larp.exe…", "Browse larp.exe…");
            Add("eng_larp_btn_releases", "Buka Halaman Rilis LARP", "Open LARP Releases");
            Add("eng_larp_downloading", "Mengunduh LARP More Better v0.7.0-hotfix2 ({0})…", "Downloading LARP More Better v0.7.0-hotfix2 ({0})…");
            Add("eng_larp_installed", "LARP More Better terpasang & aktif: {0}", "LARP More Better installed & active: {0}");
            Add("eng_larp_err", "Gagal memasang LARP More Better: {0}", "Failed to install LARP More Better: {0}");
            Add("eng_mods_synced", "Mod disinkronkan ({0} file)", "Mods synced ({0} files)");
            Add("eng_cache_auto_tag", "Cache {0} (otomatis terdeteksi)", "{0} Cache (auto-detected)");
            Add("cache_larp_pack_compiled", "{0:N0} shader + {1} pack/katalog LARP terdeteksi (hanya compile yg belum)", "{0:N0} shaders + {1} LARP pack/catalog detected (only compiles missing)");

            AddAutoTuneStrings();
            AddEngineCheckStrings();   // EngineCheckUi.cs: Cek Engine card
            AddUpdaterStrings();    // UpdaterUi.cs: GitHub update card   // AutoTuneStrings.cs: Auto Setting, PS5 Pro, owned add-ons
        }

        private static void Add(string k, string id, string en)
        {
#if GARUDA_RELEASE
            // The release package keeps its data in %LOCALAPPDATA%\GarudaLauncher (Paths.GarudaAppData).
            id = id.Replace("%LOCALAPPDATA%\\garuda", "%LOCALAPPDATA%\\GarudaLauncher");
            en = en.Replace("%LOCALAPPDATA%\\garuda", "%LOCALAPPDATA%\\GarudaLauncher");
#endif
            Id[k] = id;
            En[k] = en;
        }

        public static string Get(string lang, string key)
        {
            var dict = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? En : Id;
            string v;
            if (dict.TryGetValue(key, out v)) return v;
            if (En.TryGetValue(key, out v)) return v;
            return key;
        }

        public static string Fmt(string lang, string key, params object[] args)
        {
            return string.Format(Get(lang, key), args);
        }
    }
}
