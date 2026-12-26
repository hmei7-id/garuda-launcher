# Changelog

Semua perubahan penting Garuda Launcher dan engine garuda.exe dicatat di sini.

## [0.1.3] - 2026-12-26

- **Long-Session Crash Guards, 8-Slot Audio Command Ring, 3 ms Mip Residency Budget, Calm 45 s Mip TTL, 60 FPS Loading Cap, Reflex `bUseMinQueueTime` & `D16_S8` Headlight Shadow Bias (`garuda.exe` @ `db9e3de5` + Launcher `v0.1.3`, Zero Visual Loss, Zero Shader Recompile):**
  - **Long-Session Anti-Crash & Anti-Freeze Guard Suite (`vehfree.rs`, `vehlock.rs`, `jobpool.rs`, `poolfull.rs`, `buffer_deadline.rs`, `phone_exposure.rs`):**
    - **Vehicle GPU Buffer Free-List Guard & Lock (`LARP_VEH_FREELIST_GUARD`, `LARP_VEH_LOCK`, `LARP_VEH_REALLOC_FREE`):** Detours all 3 allocator/free paths of `standard_vehicle_2lyr_compute`, serializes them with a lightweight `SRWLOCK`, and caps list traversal to prevent permanent infinite-loop / 30 s watchdog freezes during extended driving.
    - **4× Task-Graph Batch Context Pool (`LARP_JOBPOOL_SCALE=4`):** Expands the frame task-graph parallel-for batch pool from `3 → 12` slots (`0.4 MiB`) at boot so heavy long sessions never hit the `int3` (`0x80000003` at `title+0x8F67E7`) exhaustion trap.
    - **Empty Element Pool Guard (`poolfull.rs`):** Converts the `int3` trap at `title+0xC32642` on full/unbacked element pools into a safe null return handled cleanly by all callers.
    - **High-FPS Save Deadline Fix (`buffer_deadline.rs`):** Measures title save/buffer deadlines in unpaused milliseconds instead of 30 FPS frame ticks, eliminating false *"Couldn't save"* pop-ups at high frame rates / Frame Generation.
    - **In-Game Phone Exposure Continuity (`LARP_PHONE_EXPOSURE`):** Keeps exposure adaptation running smoothly when opening and closing the in-game phone without sudden dark/bright flashes.
  - **8-Slot Per-Frame Audio Command Ring (`audio_cmd_ring.rs`, `LARP_AUDIO_RING_8`, default ON):**
    - Expands the title's 2-slot audio command ring to **8 slots** (byte-verified against 14 signatures with automatic safe fallback to 2 slots) so gameplay frames stop stalling behind the mixer. In live 65 s gameplay verification, eliminated **91 two-slot stalls** (`two_slot_would_wait=91`, `peak_inflight=4`, `0` waits `> 100 µs`, max wait `4 µs`).
  - **3 ms Mip Residency Frame Budget, 45 s Calm Mip TTL & 60 FPS Loading Screen Cap (`mips.rs`, `frame.rs`):**
    - Caps per-frame render-thread mip residency work at `3 ms` (`LARP_MIPS_FRAME_BUDGET_US=3000`, guaranteeing ≥1 job per frame while deferring bursts to `render_frame + 1`) so fast-driving texture bursts no longer spike a single frame.
    - Gently evicts unused kept mips idle for `> 45 s` during calm VRAM periods at `≤ 8 MiB/s` (`LARP_KEPT_MIP_TTL_S=45`), reducing steady kept-mip footprint (`287 → 224 MB`) with zero stutter.
    - Caps startup/loading screens at `60 FPS` without busy-wait (`LARP_LOADING_FPS=60`) to lower GPU heat and noise during loading with zero gameplay impact.
  - **Reflex `bUseMinQueueTime` & `D16_S8` Headlight Shadow Depth Bias (`reflex.rs`, `pipeline/host.rs`):**
    - Enables `bUseMinQueueTime=1` (`LARP_REFLEX_MIN_QUEUE`, default ON, with automatic driver-rejection fallback) for stronger crowded-scene GPU utilization (`99%`) and `-68%` lower non-FG present spikes (`9.1 → 2.9 ms`).
    - Scales `D16_S8` (`118`) depth bias `×256` (`LARP_D16_BIAS`, default ON) when hosted as `D24_UNORM_S8_UINT`, eliminating concentric headlight shadow ripples with **`0` shader recompile**.
  - **Verified Live `usersave` Results (RTX 3060 8 GB + i7-12700F, Series S, `1120×624 → 1920×1080` DLSS Balanced, all mods active, `0` crashes, `0` TDR 4101, `0` VRAM warnings):**
    - **Matched Dense City + XeSS FG 2× (`6,259` vs `6,261` draws):** Base rendered FPS **`28.03 → 28.71 FPS` (`+0.68 FPS`)**, displayed **`56.18 → 57.31 FPS` (`+1.13 FPS`)**, **`1% low` `24.73 → 25.17 FPS`**, **`P50/P95/P99` `35.7/38.1/39.5 → 34.9/36.8/37.5 ms`**, **`thin_p95` `7.5 → 6.5 ms`**, **`xess_over50 = 0`**, DXGI `card_peak 5,713 MB` (`kept_mb_med 224 MB`, `1,279 MB` headroom).
    - **Heavy Driving (FG OFF, pure base FPS):** **`29.57 FPS` avg (`min 28.0`, GPU `99%`)**, **`present_max 2.9 ms` (`-68%`)**, `0` frames `> 100 ms` / `> 250 ms`, DXGI `card_peak 5,486 MB` (`1,566 MB` headroom).
  - **Verification:** `105/105` `larp-game` + `76/76` `larp-gpu` unit tests passed; all hooks verified live; `1920×1080` visual inspection passed with `0` artifacts and `without_a_stored_shader=0`.
- **Zero-Recompile Upgrade from v0.0.3–v0.1.2:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Guard Anti-Crash Sesi Panjang, Audio Command Ring 8-Slot, Budget Residensi Mip `3 ms`, TTL Mip Tenang `45 dtk`, Cap Loading `60 FPS`, Reflex `bUseMinQueueTime` & `D16_S8` Depth-Bias (`garuda.exe` @ `db9e3de5` + Launcher `v0.1.3`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **Paket Proteksi Anti-Crash & Anti-Freeze Sesi Panjang (`vehfree.rs`, `vehlock.rs`, `jobpool.rs`, `poolfull.rs`, `buffer_deadline.rs`, `phone_exposure.rs`):**
    - **Guard Free-List & Lock Pool Kendaraan (`LARP_VEH_FREELIST_GUARD`, `LARP_VEH_LOCK`, `LARP_VEH_REALLOC_FREE`):** Mendetour seluruh 3 fungsi alloc/free `standard_vehicle_2lyr_compute` dengan `SRWLOCK` ringan dan batas traversal untuk mencegah freeze permanen / crash watchdog 30 detik saat berkendara lama.
    - **Ekspansi 4× Pool Konteks Task Graph (`LARP_JOBPOOL_SCALE=4`):** Memperbesar pool parallel-for dari `3 → 12` slot (`0,4 MiB`) saat boot agar sesi ramai/panjang tidak pernah terkena trap `int3` (`title+0x8F67E7`).
    - **Guard Empty Element Pool (`poolfull.rs`):** Mengubah trap `int3` (`title+0xC32642`) saat pool penuh menjadi return kosong aman.
    - **Fix Pop-Up *"Couldn't Save"* di FPS Tinggi (`buffer_deadline.rs`):** Menghitung batas waktu save/buffer dalam *unpaused milliseconds* alih-alih jumlah frame 30 FPS.
    - **Kontinuitas Eksposur HP Dalam Game (`LARP_PHONE_EXPOSURE`):** Adaptasi pencahayaan tetap halus tanpa kedip gelap/terang saat membuka/menutup HP.
  - **Audio Command Ring 8-Slot (`audio_cmd_ring.rs`, `LARP_AUDIO_RING_8`, aktif default):**
    - Memperluas ring perintah audio per-frame dari 2 slot → **8 slot** (terverifikasi 14 tanda tangan byte, fallback otomatis aman ke 2 slot). Pada uji live 65 detik langsung mencegah **91 stall** (`two_slot_would_wait=91`, `peak_inflight=4`, `0` tunggu `> 100 µs`, max wait `4 µs`).
  - **Budget Residensi Mip `3 ms`/Frame, TTL Mip `45 dtk` & Cap Loading `60 FPS` (`mips.rs`, `frame.rs`):**
    - Membatasi residensi mip render thread maksimal `3 ms`/frame (`LARP_MIPS_FRAME_BUDGET_US=3000`, minimal 1 job tetap maju) agar burst tekstur saat menyetir kencang tidak menjadi spike frametime.
    - Melepas mip nganggur `> 45 dtk` saat VRAM tenang maks `8 MiB/s` (`LARP_KEPT_MIP_TTL_S=45`), menurunkan `kept_mb_med` `287 → 224 MB` tanpa stutter.
    - Membatasi layar loading/startup di `60 FPS` tanpa busy-wait (`LARP_LOADING_FPS=60`) agar GPU lebih adem dan senyap saat loading tanpa menyentuh gameplay.
  - **Reflex `bUseMinQueueTime` & Perbaikan Bayangan Lampu Depan `D16_S8` (`reflex.rs`, `pipeline/host.rs`):**
    - Mengaktifkan `bUseMinQueueTime=1` (`LARP_REFLEX_MIN_QUEUE`, aktif default + fallback otomatis driver) untuk utilitas GPU `99%` di keramaian dan menekan `present_max` tanpa FG `-68%` (`9,1 → 2,9 ms`).
    - Menskalakan `DepthBias × 256` pada `D16_S8` (`LARP_D16_BIAS`, aktif default) untuk menghilangkan artefak cincin bayangan lampu depan mobil dengan **`0` shader recompile**.
  - **Hasil Uji Live `usersave` (RTX 3060 8 GB + i7-12700F, Series S, `1120×624 → 1920×1080` DLSS Balanced, semua mod aktif, `0` crash, `0` TDR 4101, `0` peringatan VRAM penuh):**
    - **Kota Ramai Setara + XeSS FG 2× (`6.259` vs `6.261` draws):** Base rendered FPS **`28,03 → 28,71 FPS` (`+0,68 FPS`)**, Displayed **`56,18 → 57,31 FPS` (`+1,13 FPS`)**, **`1% low` `24,73 → 25,17 FPS`**, **`P50/P95/P99` `35,7/38,1/39,5 → 34,9/36,8/37,5 ms`**, **`thin_p95` `7,5 → 6,5 ms`**, **`xess_over50 = 0`**, DXGI `card_peak 5.713 MB` (`kept_mb_med 224 MB`, headroom `1.279 MB`).
    - **Berkendara Berat (FG OFF, murni base FPS):** **`29,57 FPS` rata-rata (`min 28,0`, GPU `99%`)**, **`present_max 2,9 ms` (`-68%`)**, `0` frame `> 100 ms` / `> 250 ms`, DXGI `card_peak 5.486 MB` (headroom `1.566 MB`).
  - **Verifikasi:** `105/105` unit test `larp-game` + `76/76` `larp-gpu` lolos; seluruh hook terverifikasi live; inspeksi screenshot `1920×1080` bersih total (`0` artefak, `without_a_stored_shader=0`).
- **Update dari v0.0.3–v0.1.2 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.1.2] - 2026-12-26

- **8 GB VRAM Residency Pin, Hybrid CPU Streaming Unpin, In-RAM BCPack/Inflate Cache, Hot-Path Optimizations & Launcher Fixes (`garuda.exe` @ `7cdd396e` + Launcher `v0.1.2`, Zero Visual Loss, Zero Shader Recompile):**
  - **Title Graphics Heap `HIGH` VRAM Residency Pin (`residency.rs` / `host.rs`, `LARP_RESIDENCY_TITLE_HEAP`, default ON):**
    - Pins the title's ~174 MB graphics heap at `D3D12_RESIDENCY_PRIORITY_HIGH` via `ID3D12Device1::SetResidencyPriority` so Windows WDDM keeps the core graphics heap resident in local VRAM during long sessions on 8 GB GPUs.
  - **Hybrid 4-E-Core DirectStorage Reader Unpinning (`dstorage.rs`, `LARP_DSTORAGE_ECORES`):**
    - Raises the dedicated E-core confinement threshold (`DEDICATED_ECORES = 8`) so DirectStorage streaming workers on 4-E-core hybrid Intel CPUs (such as i7-12700F 8P+4E and i5-13400F 6P+4E) can schedule freely across all cores instead of stalling behind list translators during high-speed driving.
  - **In-RAM BCPack Hot Cache, Expanded Inflate Working Set & Pager Warm Cap (`dstorage/store.rs`, `inflate_cache.rs`, `pager.rs`):**
    - Adds a 16-shard Clock in-RAM BCPack hot cache (`LARP_BCPACK_RAM_CACHE_MB`), expands `LARP_INFLATE_CACHE_MB` up to `12288 MiB` with scaled entry capacity (`4096..=32768`), and honors higher `LARP_ARENA_KEEP` values (up to `8 GiB`) whenever system commit headroom is `>= 6 GiB` — all automatically reclaimed on `low_ram()`.
  - **Zero-Alloc Descriptor Copy, Particle Dispatch Safety Cap & Runtime Hot-Path Overhaul (`descriptor.rs`, `indirect.rs`, `draw.rs`, `queue`, `shadow`, `mips`, `poolheap`, `xmem`, `manifest.rs`):**
    - Eliminates per-call `Vec` allocations in `descriptor::copy`, caps direct and indirect dispatches of `ptfx_CS_PreRenderViewportSprite` (`186de5778eb555c8`) to prevent explosion/smoke TDR `4101` resets, adds RT mixed BLAS-before-TLAS batch splitting, shards pending pipeline blob lookups, reduces lock/scan overhead across command queues, shadows, mips, and alias pools, and registers all new runtime knobs in `manifest::RUNTIME_ONLY` so warm pipeline manifests stay intact.
  - **Launcher `v0.1.2` (`AmerBackend.cs`):**
    - Keeps DLSS Ray Reconstruction on Transformer/RR2 Preset `F` (`LARP_RR_PRESET=f`) independently of DLSS Super Resolution CNN presets (`A`–`E`), preventing Preset `E` from overriding RR2.
  - **Verified Live `usersave` Results (RTX 3060 8 GB + i7-12700F, Series S, `1120×624 → 1920×1080` DLSS Balanced, all mods active, `0` crashes, `0` TDR 4101, `0` VRAM warnings):**
    - **Dense City + XeSS FG 2×:** Base rendered FPS **`29.91` avg (`30.0–30.2` steady)**, displayed **`59.83 FPS`**, **`1% low` improved `25.23 → 25.58 FPS`**, `P50/P95/P99` `33.4 / 35.1 / 36.5 ms`, **`thin_max` slashed `-44%` (`27.0 → 15.2 ms`; `11.0 ms` with `0` frames `> 50 ms` on confirmation run)**, **`present_max` down `-32%` (`41.2 → 28.0 ms`)**, DXGI `card_peak` down **`-176 MB` (`5,834 → 5,658 MB`, `1,249 MB` headroom)**, warm world entry **`119.2 s`**.
    - **Heavy Driving (FG OFF, pure base FPS):** **`31.98 FPS` avg** (up to `36.9 FPS`), `P50 31.6 ms`, `0` frames `> 100 ms` / `> 250 ms`, DXGI `card_peak 5,507 MB` (`1,505 MB` headroom).
  - **Verification:** `77/77` `larp-gpu` + `97/97` `larp-hle::modules::dstorage` unit tests passed; `TitleHeap` `HIGH` residency & 4-E-core unpinning verified live; `1920×1080` visual inspection passed with `0` artifacts and `without_a_stored_shader=0`.
- **Zero-Recompile Upgrade from v0.0.3–v0.1.1:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Pin Residensi VRAM 8 GB, Unpinning CPU Hybrid 4 E-Core, Cache RAM BCPack/Inflate, Optimasi Hot-Path & Perbaikan Launcher (`garuda.exe` @ `7cdd396e` + Launcher `v0.1.2`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **Pin Residensi `HIGH` Heap Grafis Game (`residency.rs` / `host.rs`, `LARP_RESIDENCY_TITLE_HEAP`, aktif default):**
    - Mem-pin heap grafis game (~174 MB) di prioritas `D3D12_RESIDENCY_PRIORITY_HIGH` via `SetResidencyPriority` agar Windows WDDM tidak meng-evict heap inti dari VRAM lokal saat sesi bermain panjang pada GPU 8 GB.
  - **Unpinning Worker DirectStorage untuk CPU Hybrid 4 E-Core (`dstorage.rs`, `LARP_DSTORAGE_ECORES`):**
    - Menaikkan ambang kunci E-core (`DEDICATED_ECORES = 8`) agar worker streaming DirectStorage pada CPU hybrid 4 E-core (seperti i7-12700F 8P+4E & i5-13400F 6P+4E) dapat berjalan bebas di seluruh core tanpa tertahan translator command list saat berkendara cepat.
  - **Cache RAM BCPack 16-Shard, Perluasan Inflate Working Set & Warm Cap Pager (`dstorage/store.rs`, `inflate_cache.rs`, `pager.rs`):**
    - Menambahkan cache RAM BCPack 16-shard Clock (`LARP_BCPACK_RAM_CACHE_MB`), memperluas batas `LARP_INFLATE_CACHE_MB` hingga `12288 MiB` (`4096..=32768` entri), dan menghormati batas `LARP_ARENA_KEEP` hingga `8 GiB` saat sisa commit RAM sehat (`>= 6 GiB`) — seluruhnya dilepas otomatis saat `low_ram()`.
  - **Zero-Alloc Descriptor Copy, Batas Aman Dispatch Partikel & Optimasi Hot-Path Runtime (`descriptor.rs`, `indirect.rs`, `draw.rs`, `queue`, `shadow`, `mips`, `poolheap`, `xmem`, `manifest.rs`):**
    - Menghapus alokasi `Vec` per pemanggilan di `descriptor::copy`, membatasi dispatch langsung maupun tidak langsung `ptfx_CS_PreRenderViewportSprite` (`186de5778eb555c8`) untuk mencegah crash TDR `4101` saat ledakan/asap tebal, memisahkan batch RT campuran BLAS-sebelum-TLAS, sharding lookup blob pipeline, memangkas overhead lock/scan di antrean GPU/shadow/mips/poolheap, serta mendaftarkan seluruh switch runtime baru di `manifest::RUNTIME_ONLY` agar manifest pipeline hangat tetap utuh.
  - **Launcher `v0.1.2` (`AmerBackend.cs`):**
    - Memisahkan `LARP_RR_PRESET=f` untuk DLSS Ray Reconstruction agar preset CNN Super Resolution (`A`–`E`) tidak menimpa Preset `F` milik RR2.
  - **Hasil Uji Live `usersave` (RTX 3060 8 GB + i7-12700F, Series S, `1120×624 → 1920×1080` DLSS Balanced, semua mod aktif, `0` crash, `0` TDR 4101, `0` peringatan VRAM penuh):**
    - **Kota Ramai + XeSS FG 2×:** Base rendered FPS **`29,91` rata-rata (`30,0–30,2` steady)**, Displayed **`59,83 FPS`**, **`1% low` naik `25,23 → 25,58 FPS`**, `P50/P95/P99` `33,4 / 35,1 / 36,5 ms`, **`thin_max` turun `-44%` (`27,0 → 15,2 ms`; `11,0 ms` dengan `0` frame `> 50 ms` pada run konfirmasi)**, **`present_max` turun `-32%` (`41,2 → 28,0 ms`)**, DXGI `card_peak` turun **`-176 MB` (`5.834 → 5.658 MB`, headroom `1.249 MB`)**, loading warm **`119,2 detik`**.
    - **Berkendara Berat (FG OFF, murni base FPS):** **`31,98 FPS` rata-rata** (hingga `36,9 FPS`), `P50 31,6 ms`, `0` frame `> 100 ms` / `> 250 ms`, DXGI `card_peak 5.507 MB` (headroom `1.505 MB`).
  - **Verifikasi:** `77/77` unit test `larp-gpu` + `97/97` `larp-hle::modules::dstorage` lolos; residensi `TitleHeap` `HIGH` & unpinning 4 E-core terverifikasi live; inspeksi screenshot `1920×1080` bersih total (`0` artefak, `without_a_stored_shader=0`).
- **Update dari v0.0.3–v0.1.1 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.1.1] - 2026-12-26

- **Scoped D3D12 Buffer Barriers, 96 MiB Scratch Pool & Live-Gameplay PGO (`garuda.exe`, `garuda/v248-perf` @ `f2f97bbb` + Launcher `v0.1.1`, Zero Visual Loss, Zero Shader Recompile):**
  - **Scoped D3D12 Buffer Barriers (`LARP_SCOPED_BUFFER_BARRIERS`, default ON; `barriers.rs` / `shadow.rs` / `host.rs`):**
    - Hardware D3D12 GPU pass profiling (`LARP_GPU_TIMING=1`) revealed `title barriers` was the #1 single GPU command sink (`3.19 ms/frame` across `895.5` calls emitting `1,552.3` `D3D12_GLOBAL_BARRIER`s per frame), stalling Ampere SMs at `95 W` / `26%` memory controller.
    - Adds a non-allocating `shadow::sole_host_buffer()` resolver and translates uniquely-backed title buffer barriers into scoped `D3D12_BUFFER_BARRIER`s on their exact host `ID3D12Resource` (with per-resource deduplication, indirect-clamp widening, compute sanitization, and conservative fallback to `Global` on any alias/split/pieces range). Kill-switch: `LARP_SCOPED_BUFFER_BARRIERS=0`.
  - **Eliminated Per-Frame D3D12 Scratch Allocation Thrashing (`host.rs`, `LARP_SCRATCH_SPARE_MB`):**
    - Hardware diagnostics showed `58.83` D3D12 `CreateCommittedResource` calls (`48.20 MB`) per frame on 8 GB GPUs due to `SPARE_MOST_TIGHT = 32 MiB`. Raises the tight-budget scratch spare pool to **`96 MiB`** (and default to `128 MiB`, still trimmed automatically under VRAM pressure via `trim_idle_bind_buffers`).
  - **Live-Gameplay LLVM PGO + AVX2 Native Allocator (`alderlake` + `x86-64-v3`):**
    - Both bundled engine builds (`garuda-adl.exe` and `garuda-generic.exe`) are compiled with LLVM IR PGO recorded from **79.8 billion** pure in-world gameplay block counts plus `/O2 /arch:AVX2` native C/C++ builds (`mimalloc`, `blake3`, `zlib`).
  - **Verified Live `usersave` A/B Results (RTX 3060 8 GB + i7-12700F, Series S, `1280×720 → 1920×1080` DLSS Quality Preset E, Full Textures, all mods active, `0` crashes, `0` TDR 4101, `0` VRAM warnings):**
    - **With XeSS FG 2×:** Base rendered FPS **`26.25 → 27.34 FPS` (`+1.09 FPS` / `+4.2%`, min block `23.3 → 26.7`, peak `28.1`)**, displayed FPS **`52.96 → 54.67 FPS` (`+1.71 FPS`)**, `P50/P95/P99` **`37.7/39.9/41.0 → 36.5/38.4/39.3 ms`**, `prep_ms` **`3.55 → 3.09 ms`**, `thin_max` **`28.2 → 10.1 ms`**, DXGI `card_peak` **`5,832 → 5,786 MB`** (`1,133 MB` headroom).
    - **Native Base FPS (FG OFF, zero visual reduction):** **`30.34 FPS` avg** (`min 29.5`, `max 31.1`), `P50/P95/P99` **`32.9 / 36.3 / 38.3 ms`**, `max 42.9 ms`, **`1% low 25.11 FPS`**, **`0` frames `> 50 ms` / `> 250 ms`**, DXGI `card_peak 5,520 MB` (`1,306 MB` headroom).
  - **Verification:** `50/50` unit tests in `larp-gpu::barriers` (including 3 new scoped buffer barrier tests); clean 1920×1080 visual inspection (`route-155.png` / `route-175.png`, `0` artifacts, `without_a_stored_shader=0`).
- **Zero-Recompile Upgrade from v0.0.3–v0.1.0:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Scoped D3D12 Buffer Barriers, Pool Scratch 96 MiB & Build PGO Gameplay (`garuda.exe`, `garuda/v248-perf` @ `f2f97bbb` + Launcher `v0.1.1`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **Scoped D3D12 Buffer Barriers (`LARP_SCOPED_BUFFER_BARRIERS`, default ON; `barriers.rs` / `shadow.rs` / `host.rs`):**
    - Profiling timestamp GPU hardware (`LARP_GPU_TIMING=1`) mengungkap `title barriers` adalah beban tunggal #1 di RTX 3060 (`3,19 ms/frame` dari `895,5` panggilan yang mengeluarkan `1.552,3` `D3D12_GLOBAL_BARRIER` per frame).
    - Menambahkan lookup non-alokasi `shadow::sole_host_buffer()` untuk menerjemahkan buffer barrier unik ke `D3D12_BUFFER_BARRIER` langsung pada host `ID3D12Resource`-nya (lengkap dengan `dedup_buffers`, `widen` indirect-clamp, sanitasi compute, dan fallback aman ke `Global` bila ada alias/split/pieces). Kill-switch: `LARP_SCOPED_BUFFER_BARRIERS=0`.
  - **Eliminasi Thrashing `59` Alokasi Scratch D3D12/Frame (`host.rs`, `LARP_SCRATCH_SPARE_MB`):**
    - Menaikkan `SPARE_MOST_TIGHT` dari `32 → 96 MiB` (default `128 MiB`, tetap ter-trim otomatis saat tekanan VRAM) sehingga menghentikan `58,83` panggilan kernel `CreateCommittedResource` (`48,20 MB`) setiap frame di GPU 8 GB.
  - **Build Native LLVM PGO Gameplay + Allocator AVX2 (`alderlake` + `x86-64-v3`):**
    - Kedua varian engine (`garuda-adl.exe` & `garuda-generic.exe`) dikompilasi dengan LLVM IR PGO dari **79,8 miliar** block count gameplay murni plus `/O2 /arch:AVX2` untuk `mimalloc`/`blake3`/`zlib`.
  - **Hasil Uji A/B Live `usersave` (RTX 3060 8 GB + i7-12700F, Series S, `1280×720 → 1920×1080` DLSS Quality Preset E, Tekstur Full, semua mod aktif, `0` crash, `0` TDR 4101, `0` peringatan VRAM penuh):**
    - **Dengan XeSS FG 2×:** Base rendered FPS **`26,25 → 27,34 FPS` (`+1,09 FPS` / `+4,2%`, blok min `23,3 → 26,7`, puncak `28,1`)**, Displayed FPS **`52,96 → 54,67 FPS` (`+1,71 FPS`)**, `P50/P95/P99` **`37,7/39,9/41,0 → 36,5/38,4/39,3 ms`**, `prep_ms` **`3,55 → 3,09 ms`**, `thin_max` **`28,2 → 10,1 ms`**, DXGI `card_peak` **`5.832 → 5.786 MB`** (headroom `1.133 MB`).
    - **Native Base FPS (FG OFF, 0% turun visual):** **`30,34 FPS` rata-rata** (`min 29,5`, `max 31,1`), `P50/P95/P99` **`32,9 / 36,3 / 38,3 ms`**, `max 42,9 ms`, **`1% low 25,11 FPS`**, **`0` frame `> 50 ms` / `> 250 ms`**, DXGI `card_peak 5.520 MB` (headroom `1.306 MB`).
  - **Verifikasi:** `50/50` unit test `larp-gpu::barriers` lulus; inspeksi screenshot 1920×1080 (`route-155.png` / `route-175.png`) bersih total (`0` artefak, `without_a_stored_shader=0`).
- **Update dari v0.0.3–v0.1.0 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.1.0] - 2026-12-25

- **Long-Session Crash Guard & Dynamic Descriptor Slot Expansion (`garuda.exe`, `garuda/v248-perf` @ `8bfc2006` + Launcher `v0.1.0`, Zero Visual Loss, Zero Shader Recompile):**
  - **Animation/Pose Pool Defragmenter & Free-List Crash Guard (`anim_defrag_guard.rs`):**
    - Fixes `0xC0000005` (`read 0xFFFFFFFFFFFFFFFF`) force-closes at `title+0x4DD64EC` (`freelist_unlink`, `0x4DD64B0`) triggered from the compacting animation/pose pool defragmenter (`0x4F87510` ← `0x47AE0A0`) during extended ~25–30+ minute gameplay and mission sessions.
    - Installs two layered detours for Series 1.0.2.1: (1) a pre-flight sweep validator on `title+0x4F87510` that checks `0xF00D` block magic, `size >= 0x10`, allocated state of adjacent moved blocks, `[start, end)` bounds, and free-list pointers before compacting (cleanly skipping compaction on corruption while the title's allocator seamlessly uses its non-moving fallback heap), and (2) a safety guard on `title+0x4DD64B0` across all 5 callers (`alloc`, `free`, `defrag`) so corrupted/non-canonical links can never be dereferenced.
  - **+50% Dynamic Single/Bundle Descriptor Headroom (`crates/larp-gpu/src/descriptor/host.rs`):**
    - Expands `SINGLES` from `131,072` (`1 << 17`) to **`196,608`** (`3 << 16`) while keeping `LIST_SLOTS` (`393,216`) fixed (`STAGED = 196,608`), eliminating `dynamic descriptor slots: no free run` draw drops observed after ~25 minutes in long sessions with `0` shader recompile (`title_end` and baked shader limits remain identical).
  - **Cumulative `v0.1.0` Milestone Engine Stack (from `v0.0.9`–`v0.0.12`):** Includes all verified performance, VRAM, stability, and localization upgrades — WDDM local VRAM reservation (`LARP_VRAM_RESERVE=auto`), 4 KiB texture array/volume packing, D3D12MA `MIN_HOLE` fragmentation guard, 384 MiB FG burst headroom, bounded XeSS FG present queue, texture streaming metadata pool expansion (`40k → 60k`) & underflow guards, 19 VODKA runtime optimizations, and the **3,447-entry** Indonesian subtitle add-on pack (`zz_garuda_tambahan.json`).
  - **Verification:** `4/4` unit tests in `anim_defrag_guard` (including exact crash reproduction) + `32/32` unit tests in `descriptor::host`; live `usersave` verification confirmed both guards installed cleanly, `capacity=196608 staged=196608` active, `without_a_stored_shader=0` (`0` shader recompile), `0` crashes, `0` TDR 4101, `0` VRAM-full warnings, and clean 1920×1080 visual inspection (`route-155.png` / `route-175.png`).
- **Zero-Recompile Upgrade from v0.0.3–v0.0.12:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Guard Anti-FC Sesi Panjang & Ekspansi Dynamic Descriptor Slot (`garuda.exe`, `garuda/v248-perf` @ `8bfc2006` + Launcher `v0.1.0`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **Guard Anti-Crash Defragmenter Pool Animasi & Free-List (`anim_defrag_guard.rs`):**
    - Memperbaiki force close `0xC0000005` (`read 0xFFFFFFFFFFFFFFFF`) di `title+0x4DD64EC` (`freelist_unlink`, `0x4DD64B0`) yang dipicu oleh defragmenter pool animasi/pose (`0x4F87510` ← `0x47AE0A0`) saat sesi bermain panjang (~25–30+ menit) dan transisi misi.
    - Memasang dua lapisan detour untuk Series 1.0.2.1: (1) validator sweep di `title+0x4F87510` yang memeriksa magic `0xF00D`, ukuran `>= 0x10`, status allocated blok tetangga, batas `[start, end)`, dan pointer free-list sebelum kompaksi dijalankan (melewati tick secara aman bila ada blok rusak), serta (2) guard sabuk pengaman di `title+0x4DD64B0` untuk seluruh 5 pemanggil (`alloc`, `free`, `defrag`) agar pointer rusak/non-kanonikal tidak pernah didereferensi.
  - **Ekspansi +50% Kapasitas Dynamic Descriptor Slot (`crates/larp-gpu/src/descriptor/host.rs`):**
    - Memperbesar `SINGLES` dari `131.072` menjadi **`196.608`** sambil mempertahankan total `LIST_SLOTS` (`393.216`, `STAGED = 196.608`), menghilangkan peringatan `dynamic descriptor slots: no free run` dan drop draw di sesi bermain >25 menit tanpa mengubah batas shader (`0` shader recompile).
  - **Rangkuman Milestone `v0.1.0` (mencakup `v0.0.9`–`v0.0.12`):** Memuat seluruh optimasi performa, VRAM, stabilitas, dan lokalisasi — reservasi VRAM lokal WDDM otomatis (`LARP_VRAM_RESERVE=auto`), packing 4 KiB texture array/volume, guard fragmentasi `MIN_HOLE`, cadangan headroom FG 384 MiB, antrean present XeSS FG terukur, ekspansi metadata pool tekstur (`40k → 60k`) & guard underflow, 19 optimasi runtime VODKA, serta paket subtitle Indonesia **3.447 entri** (`zz_garuda_tambahan.json`).
  - **Verifikasi:** `4/4` unit test `anim_defrag_guard` + `32/32` unit test `descriptor::host`; uji live `usersave` memastikan kedua guard terpasang bersih, `capacity=196608 staged=196608` aktif, `without_a_stored_shader=0` (`0` recompile shader), `0` crash, `0` TDR 4101, `0` peringatan VRAM penuh, dan inspeksi visual 1920×1080 lulus 100%.
- **Update dari v0.0.3–v0.0.12 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.0.12] - 2026-12-25

- **Long-Session VRAM Stability, Fragmentation Guard, 4 KiB Texture Array Packing & Frame Pacing Fixes (`garuda.exe`, `garuda/v248-perf` @ `d4c86085` + Launcher `v0.0.12`, Zero Visual Loss, Zero Shader Recompile):**
  - **Automatic WDDM Local VRAM Reservation (`LARP_VRAM_RESERVE=auto`, `cardmem.rs` / `host.rs` / `pipeline/manifest.rs` — ported from AMER `v6.0.4` `b5909cb`):** Automatically calls `IDXGIAdapter3::SetVideoMemoryReservation` on GPUs with `< 10 GiB` dedicated VRAM (1s cadence, `32 MiB` hysteresis, max 5 refusals) so Windows WDDM / DWM / background apps cannot shrink the game's VRAM budget during multi-hour sessions (`3,761 MB` reserved with `0` refusals on RTX 3060 8 GB; `LARP_VRAM_RESERVE` marked runtime-only so pipeline manifests stay identical).
  - **Expanded 4 KiB Small-Alignment Texture Packing (`texheap.rs` / `d3d12ma/shim.cpp` — ported from LarpCity `v1.4-rc.3` `#455`):** Extends 4 KiB small-alignment packing to eligible texture arrays and 3D volumes (`mip0_fits_small`), keeps `> 128 KiB` 4 KiB-aligned textures out of the tiny 4 KiB pool to avoid internal fragmentation, and rejects `D3D12_RESOURCE_FLAG_USE_TIGHT_ALIGNMENT` safely.
  - **D3D12MA Defragmentation Hole Guard (`d3d12ma/shim.cpp` — ported from AMER `v6.0.2/v6.0.4` `404984b`):** Checks each pool's largest contiguous free block (`MIN_HOLE[5]`) before triggering relocation churn so fragmented heaps do not waste frame time on doomed moves.
  - **Swapchain Retirement Alignment, Effective FG Pacing & Occluded F9 Accounting (`slotfree.rs` / `host.rs` / `dlssfg.rs` — ported from VODKA `v0.9.0` `5808e5b9`):** Aligns descriptor/texture retirement depth with active swapchain buffer count (`LARP_SWAPCHAIN_BUFFERS`), ensures native pacing stays eligible whenever FG is blocked/unavailable, and prevents occluded `Present` calls from inflating displayed FG counts.
  - **DLSS Ray Reconstruction Guide Cleanup & FastMap Hot-Path (`dlss.rs` / `draw.rs` — ported from VODKA `v0.9.0` `f00685be` & Whiskey `v0.7.7`):** Releases Ray Reconstruction guide resources when toggling DLSS off (`crate::rr::release_guides()`) and switches `HEAP_PICKS` to `FastMap`.
  - **Matched-Scene Live A/B Results vs `v0.0.11` (RTX 3060 8 GB + i7-12700F, Series S, `1280×720 → 1920×1080` DLSS Quality Preset E, Texture Detail Full):**
    - **Matched Spawn (`~8,147–8,503 draws/frame`):** Base rendered FPS `28.68 → 28.76 FPS` (XeSS base `28.60 → 29.24 FPS`, XeSS 2× displayed `57.18 → 58.50 FPS`), **1% low `21.49 → 22.64 FPS` (`+5.4%`)**, `P50 34.5 → 33.7 ms`, `P95 39.4 → 37.6 ms`, **`P99 44.2 → 41.2 ms` (`-3.0 ms`)**, frames `> 33.33 ms` `86.9% → 60.1%`, `0` frames `> 100 ms` / `> 250 ms`, stranded layer-heap waste (`free_in_layer_heaps_mb`) **`692 → 589 MB` (`-103 MB`)**, peak `nvidia-smi` VRAM `7,349 → 7,308 MiB` (`-41 MiB`), WDDM VRAM reserved **`3,761 MB`** (`0` refusals).
    - **Driving Route + Visual Inspection (`2,132 frames`):** Base rendered FPS **`32.67 FPS`** (min block `27.5 FPS`), XeSS 2× displayed **`65.36 FPS`**, `P50 30.5 ms`, `P95 38.0 ms`, `P99 43.6 ms`, `Max 52.4 ms`, `1% low 21.21 FPS`, `0` frames `> 100 ms` / `> 250 ms`, DXGI `card_mb 6,330/6,334 MB` of `7,243 MB` budget (`min_headroom_mb 698 MB`, `reserved_mb 3,761 MB`, `level = 0`, `0` VRAM-full warnings, `0` visual bugs, `0` crashes, `0` TDR 4101).
- **Zero-Recompile Upgrade from v0.0.3–v0.0.11:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Stabilitas VRAM Sesi Panjang, Guard Fragmentasi Heap, Packing 4 KiB Texture Array & Perbaikan Frame Pacing (`garuda.exe`, `garuda/v248-perf` @ `d4c86085` + Launcher `v0.0.12`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **Reservasi VRAM Lokal WDDM Otomatis (`LARP_VRAM_RESERVE=auto`, `cardmem.rs` / `host.rs` / `pipeline/manifest.rs` — port AMER `v6.0.4` `b5909cb`):** Memanggil `IDXGIAdapter3::SetVideoMemoryReservation` secara otomatis pada GPU `< 10 GiB` VRAM (interval 1 detik, histeresis `32 MiB`, maks 5 penolakan) agar Windows WDDM / DWM / aplikasi latar belakang tidak menyusutkan budget VRAM saat bermain berjam-jam (`3.761 MB` tereservasi dengan `0` penolakan di RTX 3060 8 GB; `LARP_VRAM_RESERVE` ditandai runtime-only agar manifest pipeline tetap identik).
  - **Perluasan Packing 4 KiB untuk Texture Array & 3D Volume (`texheap.rs` / `d3d12ma/shim.cpp` — port LarpCity `v1.4-rc.3` `#455`):** Memperluas 4 KiB small-alignment ke texture array dan volume 3D yang memenuhi syarat (`mip0_fits_small`), memisahkan tekstur 4 KiB `> 128 KiB` agar tidak memecah pool 4 KiB, dan menolak flag `USE_TIGHT_ALIGNMENT` secara aman.
  - **Guard Fragmentasi Defrag D3D12MA (`d3d12ma/shim.cpp` — port AMER `v6.0.2/v6.0.4` `404984b`):** Memeriksa ruang kontigu bebas terbesar (`MIN_HOLE[5]`) sebelum memicu relokasi agar heap yang terfragmentasi tidak membuang waktu frame pada pemindahan yang gagal.
  - **Penyelarasan Kedalaman Swapchain, Effective FG Pacing & Akuntansi F9 (`slotfree.rs` / `host.rs` / `dlssfg.rs` — port VODKA `v0.9.0` `5808e5b9`):** Menyelaraskan kedalaman retirement descriptor/tekstur dengan `LARP_SWAPCHAIN_BUFFERS`, memastikan native pacing tetap aktif saat FG tidak berjalan/diblokir, dan mencegah `Present` occluded menggembungkan hitungan frame FG.
  - **Pembersihan Guide DLSS Ray Reconstruction & FastMap Hot-Path (`dlss.rs` / `draw.rs` — port VODKA `v0.9.0` `f00685be` & Whiskey `v0.7.7`):** Melepas resource guide Ray Reconstruction saat DLSS dimatikan (`crate::rr::release_guides()`) dan mengalihkan `HEAP_PICKS` ke `FastMap`.
  - **Hasil Uji A/B Live vs `v0.0.11` (RTX 3060 8 GB + i7-12700F, Series S, `1280×720 → 1920×1080` DLSS Quality Preset E, Texture Detail Full):**
    - **Scene Identik (`~8.147–8.503 draws/frame`):** Base rendered FPS `28,68 → 28,76 FPS` (XeSS base `28,60 → 29,24 FPS`, XeSS 2× tampil `57,18 → 58,50 FPS`), **1% low `21,49 → 22,64 FPS` (`+5,4%`)**, `P50 34,5 → 33,7 ms`, `P95 39,4 → 37,6 ms`, **`P99 44,2 → 41,2 ms` (`-3,0 ms`)**, frame `> 33,33 ms` turun `86,9% → 60,1%`, `0` frame `> 100 ms` / `> 250 ms`, ruang terbuang di heap (`free_in_layer_heaps_mb`) **`692 → 589 MB` (`-103 MB`)**, peak VRAM `nvidia-smi` `7.349 → 7.308 MiB` (`-41 MiB`), reservasi WDDM VRAM **`3.761 MB`** (`0` refusal).
    - **Rute Berkendara + Inspeksi Visual (`2.132 frame`):** Base rendered FPS **`32,67 FPS`** (blok min `27,5 FPS`), XeSS 2× tampil **`65,36 FPS`**, `P50 30,5 ms`, `P95 38,0 ms`, `P99 43,6 ms`, `Max 52,4 ms`, `1% low 21,21 FPS`, `0` frame `> 100 ms` / `> 250 ms`, DXGI `card_mb 6.330/6.334 MB` dari budget `7.243 MB` (`min_headroom_mb 698 MB`, `reserved_mb 3.761 MB`, `level = 0`, `0` peringatan VRAM penuh, `0` bug visual, `0` crash, `0` TDR 4101).
- **Update dari v0.0.3–v0.0.11 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.0.11] - 2026-12-25

- **8 GB VRAM Headroom, Base FPS & 1% Low Pacing Optimization (`garuda.exe`, `garuda/v248-perf` @ `fd6e43dc` + Launcher `v0.0.11`, Zero Visual Loss, Zero Shader Recompile):**
  - **Reserved Frame Generation Burst VRAM Headroom (`xefg.rs`, `cardmem.rs`, `mips.rs` — ported from VODKA `v0.9.0` `5347af8b` / `f994df72` / `efeaa2a5`):** Reserves `384 MiB` of burst headroom for 2x Frame Generation (`target_mb` lowered from `7,038 → 6,654 MB` on an 8 GB GPU) so idle heap/bind trimming and texture compaction engage proactively before DXGI hits the `98%` `"VRAM is full"` / WDDM PCIe paging cliff, while keeping mid-range (Band 2) and near-camera (Band 3) textures **100% full detail** (`0` mip drop) and keeping kept-mip trim on `base_target()`.
  - **Removed Unbounded `LARP_KEPT_MIPS_MB=8192` Override on ≤8 GB GPUs (`AmerBackend.cs`):** GPUs with `< 10 GB` VRAM now use the engine's safe target-scaled ceiling (`~292 MiB` on 8 GB cards) instead of letting dead unused mips balloon to `600–1,370 MB` (`≥ 10 GB` GPUs keep uncapped kept mips).
  - **Bounded XeSS FG In-Flight Present Queue (`host.rs`):** Defaults `paced_in_flight` to `2` when Intel XeSS Frame Generation is presenting (still overridable via `LARP_PRESENT_MAX_INFLIGHT`), preventing `Presenter::ahead` queue pileup, reducing peak VRAM, and slashing `present_ms` / `thin_wait_ms` spikes.
  - **Fixed Placeholder Descriptor Slot Leak (`draw.rs` — ported from VODKA `v0.9.0` `f00685be`):** Returns placeholder descriptor slots on shape mismatch instead of consuming a fresh slot on every bind.
  - **Matched-Scene Live A/B Results (RTX 3060 8 GB + i7-12700F, Series S, `1280×720 → 1920×1080` DLSS Quality Preset E, Texture Detail Full, `~8,459–8,738 draws/frame`):**
    - **Base Rendered FPS:** **`27.51 → 29.42 FPS` (`+6.9%`)**, min block `25.80 → 27.20 FPS` *(displayed FPS scales 2× with active foreground XeSS 2x Frame Generation)*.
    - **1% Low Base FPS:** **`18.63 → 23.52 FPS` (`+26.2%`)**.
    - **Frametime Stability:** `P50 35.8 → 34.1 ms`, `P95 40.6 → 35.7 ms` (`-4.9 ms`), `P99 49.1 → 38.3 ms` (`-10.8 ms` / `-22.0%`), `Max 67.1 → 53.6 ms`, frames `> 50 ms` **`12 → 1` (`-91.7%`)**, `0` frames `> 250 ms`, `present_max 42.1 → 33.0 ms`, `thin_max 50.4 → 32.7 ms`.
    - **VRAM Usage & Headroom:** `kept_mb 597–891 → 292–293 MB`, DXGI `card_mb 6,662–6,773 → 6,469–6,544 MB`, `nvidia-smi` peak VRAM **`7,351–7,453 → 7,069–7,121 MiB` (`-282 to -332 MiB`)**, minimum VRAM headroom **`351–359 → 688–692 MB` (~2×)**, `max_pressure_level = 0`, `0` visual bugs, `0` crashes, `0` TDR 4101.
- **Indonesian Subtitle Pack Update (`garuda_engine\bin\lang\id-ID\zz_garuda_tambahan.json` — `591 → 3,447` Entries):**
  - Added **+2,856** verified Indonesian subtitle & UI translations (total active dictionary `666,319` entries, `0` tag/format errors), covering live mission/free-roam dialogue, Cellerica/Manifestick/Andy promo & delivery scenes, telenovela (`~t~Dalam bahasa Spanyol:`), Tyrone/Lori, hospital, Cuban/gang combat lines, Captain Méndez / hard-drive auction, 12 half-translated multi-segment `~sl:` lines, 1,455 `In <Lang>:` prefixes, 543 `~tone~ [...] ~tone~` descriptions, 142 `~b~Disponsori~b~` labels, and 26 `Teks Gambar:` overlays.
- **Zero-Recompile Upgrade from v0.0.3–v0.0.10:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Optimasi Headroom VRAM 8 GB, Base FPS & Stabilitas 1% Low (`garuda.exe`, `garuda/v248-perf` @ `fd6e43dc` + Launcher `v0.0.11`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **Cadangan Ruang VRAM Frame Generation (`xefg.rs`, `cardmem.rs`, `mips.rs` — port VODKA `v0.9.0` `5347af8b` / `f994df72` / `efeaa2a5`):** Mencadangkan headroom `384 MiB` untuk Frame Generation 2x (`target_mb` turun dari `7.038 → 6.654 MB` di GPU 8 GB) agar pembersihan heap/bind menganggur dan kompaksi tekstur aktif lebih awal sebelum menyentuh batas `98%` `"VRAM is full"` / paging PCIe WDDM, **tanpa menurunkan ketajaman tekstur jarak menengah (Band 2) dan jarak dekat (Band 3)** (`0` penurunan mip).
  - **Menghapus Override `LARP_KEPT_MIPS_MB=8192` di GPU ≤ 8 GB (`AmerBackend.cs`):** GPU `< 10 GB` kini memakai batas aman engine (~`292 MiB` pada kartu 8 GB) sehingga cache tekstur mati tidak membengkak hingga `600–1.370 MB` (GPU ≥ 10 GB tetap tanpa batas).
  - **Pembatasan Antrean Present XeSS FG (`host.rs`):** Default `paced_in_flight = 2` saat XeSS FG aktif (tetap bisa diubah lewat `LARP_PRESENT_MAX_INFLIGHT`) untuk mencegah penumpukan antrean `Presenter::ahead`, menurunkan puncak VRAM, dan memangkas lonjakan `present_ms` / `thin_wait_ms`.
  - **Perbaikan Kebocoran Slot Descriptor (`draw.rs` — port VODKA `v0.9.0` `f00685be`):** Mengembalikan slot descriptor placeholder saat terjadi *shape mismatch*.
  - **Hasil Uji A/B Live Setara 1:1 (RTX 3060 8 GB + i7-12700F, Series S, `1280×720 → 1920×1080` DLSS Quality Preset E, Texture Full, `~8.459–8.738 draws/frame`):**
    - **Base Rendered FPS:** **`27,51 → 29,42 FPS` (`+6,9%`)**, blok terendah `25,80 → 27,20 FPS` *(FPS tampil 2× mengikuti XeSS 2x Frame Generation saat foreground aktif)*.
    - **1% Low Base FPS:** **`18,63 → 23,52 FPS` (`+26,2%`)**.
    - **Stabilitas Frametime:** `P50 35,8 → 34,1 ms`, `P95 40,6 → 35,7 ms` (`-4,9 ms`), `P99 49,1 → 38,3 ms` (`-10,8 ms` / `-22,0%`), `Max 67,1 → 53,6 ms`, frame `> 50 ms` **`12 → 1` (`-91,7%`)**, `0` frame `> 250 ms`, `present_max 42,1 → 33,0 ms`, `thin_max 50,4 → 32,7 ms`.
    - **VRAM & Headroom:** `kept_mb 597–891 → 292–293 MB`, DXGI `card_mb 6.662–6.773 → 6.469–6.544 MB`, peak `nvidia-smi` **`7.351–7.453 → 7.069–7.121 MiB` (`-282 s/d -332 MiB`)**, headroom minimum **`351–359 → 688–692 MB` (~2× lipat)**, `max_pressure_level = 0`, `0` bug visual, `0` crash, `0` TDR 4101.
- **Pembaruan Paket Subtitle Indonesia (`garuda_engine\bin\lang\id-ID\zz_garuda_tambahan.json` — `591 → 3.447` Entri):**
  - Menambahkan **+2.856** terjemahan subtitle & UI Bahasa Indonesia terverifikasi (total kamus aktif `666.319` entri, `0` error tag/format), mencakup dialog misi/free-roam dari audit RAM & tangkapan teks live (adegan promo/antar Cellerica/Manifestick/Andy, telenovela `~t~Dalam bahasa Spanyol:`, Tyrone/Lori, rumah sakit, dialog kombat geng Kuba, Kapten Méndez / lelang hard drive, 12 baris `~sl:` yang sebelumnya setengah terjemah, 1.455 prefiks `In <Lang>:`, 543 tag `~tone~`, 142 label `~b~Disponsori~b~`, dan 26 label `Teks Gambar:`).
- **Update dari v0.0.3–v0.0.10 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.0.10] - 2026-12-24

- **Long-Session / Mission Texture Streaming Crash Fixes (`garuda.exe`, `garuda/v248-perf` @ `467091f1`, Zero Shader Recompile):**
  - **Fixed `xmem_stream_pool_release` Underflow Crash (`0x80000003` at `+0x221C150`):**
    - Guarded `job_add_entry` (`0xFD359`, `mip_stream_guard.rs`) so `cur == 0 && wanted == 0` empty-slot cleanup entries no longer read `class.pages[E]` out of bounds (`class.slices`) and falsely decrement small-bucket counters (`b0..b6`), preventing under-reserved `job.pages_in`.
    - Replaced the unchecked `(pages_in << 16) - counter` cast in `residency_update` (`apps/larp/src/mips.rs`) with signed `pool_adjust(delta)` + `xmem_stream_pool_take` (`0x221C0C0`) and atomic `POOL_DEBT` absorption on subsequent releases so `xmem_stream_pool_release` can never receive a wrapped negative `u64` or underflow.
  - **Fixed Texture Streaming Metadata Pool Exhaustion (`0x80000003` at `+0x3E425DA`):** Expanded the Series 1.0.2.1 texture streaming metadata pool capacity from `40,000` to `60,000` entries (preserving `u16` free-list sentinels) to prevent crashes during 20–40+ minute play sessions and heavy mission area transitions.
  - **Fixed First-Mip Range Underflow (`0xC0000005` at `+0xFD193`):** Guarded `r14 == 0` in `job_add_entry` (`0xFD188`) so entry zero never indexes `[r15 + r8*2 + 0x18]` with `r8 = 0xFFFFFFFF`.
  - **Zero-Recompile Upgrade from v0.0.3–v0.0.9:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Perbaikan Crash / FC Texture Streaming Saat Main Lama & Misi (`garuda.exe`, `garuda/v248-perf` @ `467091f1`, Nol Shader Recompile):**
  - **Perbaikan Crash Underflow `xmem_stream_pool_release` (`0x80000003` di `+0x221C150`):**
    - Menambahkan guard di `job_add_entry` (`0xFD359`, `mip_stream_guard.rs`) agar entri cleanup `cur == 0 && wanted == 0` tidak lagi membaca `class.pages[E]` out-of-bounds (`class.slices`) dan mengurangi counter bucket kecil secara keliru.
    - Mengganti cast `(pages_in << 16) - counter` di `residency_update` (`apps/larp/src/mips.rs`) dengan `pool_adjust(delta)` bertanda + `xmem_stream_pool_take` (`0x221C0C0`) serta penyerapan `POOL_DEBT` atomik, sehingga `xmem_stream_pool_release` tidak mungkin lagi menerima nilai negatif wrap-around atau mengalami underflow.
  - **Perbaikan Habisnya Metadata Pool Texture Streaming (`0x80000003` di `+0x3E425DA`):** Memperluas kapasitas metadata pool streaming tekstur Series 1.0.2.1 dari `40.000` menjadi `60.000` entri (tetap menyisakan sentinel free-list `u16`) untuk mencegah FC saat sesi bermain 20–40+ menit dan transisi area misi.
  - **Perbaikan Underflow Indeks First-Mip (`0xC0000005` di `+0xFD193`):** Menambahkan guard `r14 == 0` di `job_add_entry` (`0xFD188`) agar entri ke-0 tidak pernah mengindeks dengan `r8 = 0xFFFFFFFF`.
  - **Update dari v0.0.3–v0.0.9 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.0.9] - 2026-12-23

- **Engine Performance, Pacing & Stability Overhaul (`garuda.exe`, `garuda/v248-perf`, Matched Single-CGU Fat LTO + LLVM PGO `x86-64-v3`, Zero Visual Loss, Zero Shader Recompile):**
  - **19 Verified Runtime Optimizations & Fixes Ported from VODKA `v0.9.0` & `v0.9.1`:**
    - **Eliminated GPU Copy-Queue & Upload Bubbles:** `LARP_PRELUDE_UPLOADS` (moves small uploads into the prelude pass), `LARP_PIECES_READ_IN_PLACE` with unreadable upload zeroing (`pieces.rs`), `LARP_SAFECOPY_COMPACT`, and write-watch known-view pre-filtering.
    - **Lower CPU Overhead & Better Hybrid Scheduling:** Hybrid CPU unbound GPU worker sizing (`#4905`), `LARP_CLAMP_HOIST`, `LARP_DESC_READ_YIELD`, skip completed heap-pass waits (`#5121`), 3 native back buffers with unified present flight limits, zero-alloc repeated `LARP_TEXT_DUMP` lookups (`localize.rs`), release-mode skip of diagnostics-only `texevents::left`, and SDL 16 ms idle poll (`#5225`).
    - **Visual & Stability Fixes (`v0.9.0` + `v0.9.1`):** Night glass flicker fix (`#5123`), shadow prune (`#5432`), texture arena recheck (`#5377`), reject geometry without initial upload (`#5129`), and clean DLSS-G command list release when Frame Generation stops (`#5407`).
  - **Matched Single-CGU Fat LTO + Live-Gameplay LLVM PGO (`x86-64-v3`):** Profiled on live in-world gameplay (`134.6B` block counts across `26,417` functions) and unified across `bin\garuda.exe`, `cpu\garuda-generic.exe`, and `cpu\garuda-adl.exe` so both fresh installs and automatic updates receive the PGO engine.
  - **Honest ABBA Benchmark Results (RTX 3060 8 GB + i7-12700F, Series S, `1920x1080` DLSS Quality, `texture_detail=full`, active settings untouched — base rendered FPS reported separately from Frame Generation):**
    - **Stationary ABBA:** Base rendered FPS **`32.66 → 33.44 FPS` (`+0.78 FPS` / `+2.4%`)**, `P50 30.62 → 29.87 ms`, `P95 31.89 → 31.17 ms`, `P99 32.73 → 31.49 ms` (`-1.24 ms`), frames `> 33.33 ms` **`34.5 → 16` (`-53.6%`)**, `thin_slow (>= 8 ms)` **`100 → 66` (`-34.0%`)**, `thin_wait` avg **`1.9 → 1.3 ms`**, GPU utilization **`90.7% → 93.4%`**, `0` dropped draws, `0` crashes, `0` display resets. *(Displayed FPS scales with your active 2x Frame Generation in foreground.)*
    - **Moving Route + Visual Verification:** **`29.37` base rendered FPS** (`P99 37.33 ms`, `Max 48.70 ms`, `0` frames `> 50 ms`, `0` frames `> 250 ms`) vs baseline `27.74` base FPS (`P99 40.49 ms`, `Max 346.40 ms`), with `0` visual bugs and `0` `"MEMUAT PIPELINE"` gameplay overlays.
  - **Tested & Eliminated (Excluded):** `LARP_THIN_PRIORITY_HOLD=1` (`-2.5 FPS` regression on hybrid i7-12700F), `LARP_XEFG_ASYNC=1` (`DXGI_ERROR_INVALID_CALL` device removal under XeSS FG 1.3.1 on RTX 3060), and retired Opex replacement shaders (known NVIDIA black clothes/foliage flicker bugs & cache invalidation).
- **Launcher Improvements (`v0.0.9`):**
  - **3 Music Players Master Toggle:** Dedicated toggle in **Mods** to cleanly enable/disable Spotify, Apple Music, and YouTube Music plugins/scripts (`.disabled`) without deleting files or configs.
  - **Isolated Profile Homes (`--home` / `GARUDA_LAUNCHER_HOME`):** Supports isolated launcher profiles with `[ProfileName]` in the window title and isolated mod directories.
  - **Mod Sync & Junction Storage Fixes:** 2-way engine mod sync now preserves `.disabled` `.asi` mods without re-enabling them; cache free-space checks now use `GetDiskFreeSpaceEx` so directory junctions report the target SSD volume's actual free space.
- **Zero-Recompile Upgrade from v0.0.3–v0.0.8:** `crates/larp-shader/` and `shader-replace/` remain 100% untouched (`0` shader recompile; existing `garuda_engine/cache/` is reused immediately).

- **Optimasi Performa, Frame Pacing & Stabilitas Engine (`garuda.exe`, `garuda/v248-perf`, Single-CGU Fat LTO + LLVM PGO `x86-64-v3`, Nol Penurunan Visual, Nol Shader Recompile):**
  - **19 Optimasi Runtime & Perbaikan Terverifikasi dari VODKA `v0.9.0` & `v0.9.1`:**
    - **Menghilangkan Bubble Copy-Queue & Upload GPU:** `LARP_PRELUDE_UPLOADS` (memindahkan upload kecil ke pass prelude agar GPU tidak menganggur menunggu antrean copy), `LARP_PIECES_READ_IN_PLACE` + pengaman zeroing upload (`pieces.rs`), `LARP_SAFECOPY_COMPACT`, dan penyaringan known-view sebelum alokasi interval write-watch.
    - **Overhead CPU Lebih Rendah & Penjadwalan CPU Hybrid:** Penyesuaian worker GPU unbound untuk CPU hybrid (`#4905`), `LARP_CLAMP_HOIST`, `LARP_DESC_READ_YIELD`, melewati wait heap-pass yang sudah selesai (`#5121`), 3 back buffer native dengan batas antrean present terpadu, pencarian `LARP_TEXT_DUMP` zero-alloc (`localize.rs`), melewati diagnostik `texevents::left` di rilis, serta polling idle SDL 16 ms (`#5225`).
    - **Perbaikan Visual & Stabilitas (`v0.9.0` + `v0.9.1`):** Perbaikan kedip kaca malam (`#5123`), pruning bayangan (`#5432`), pengecekan ulang arena tekstur (`#5377`), menolak geometri tanpa upload awal (`#5129`), dan pelepasan bersih command list DLSS-G saat Frame Generation dimatikan (`#5407`).
  - **Build Single-CGU Fat LTO + LLVM PGO Gameplay Live (`x86-64-v3`):** Dilatih langsung pada sesi gameplay nyata (`134,6 miliar` eksekusi blok di `26.417` fungsi) dan disamakan di `bin\garuda.exe`, `cpu\garuda-generic.exe`, serta `cpu\garuda-adl.exe` agar semua instalasi baru dan update otomatis langsung menerima engine PGO.
  - **Hasil Benchmark ABBA Jujur (RTX 3060 8 GB + i7-12700F, Series S, `1920x1080` DLSS Quality, `texture_detail=full`, setting aktif tidak diubah — base rendered FPS dipisahkan dari Frame Generation):**
    - **Uji Stasioner ABBA:** Base rendered FPS **`32,66 → 33,44 FPS` (`+0,78 FPS` / `+2,4%`)**, `P50 30,62 → 29,87 ms`, `P95 31,89 → 31,17 ms`, `P99 32,73 → 31,49 ms` (`-1,24 ms`), frame `> 33,33 ms` **`34,5 → 16` (`-53,6%`)**, `thin_slow (>= 8 ms)` **`100 → 66` (`-34,0%`)**, rata-rata `thin_wait` **`1,9 → 1,3 ms`**, utilisasi GPU **`90,7% → 93,4%`**, `0` dropped draw, `0` crash, `0` reset display. *(Displayed FPS mengikuti Frame Generation 2x aktif di foreground.)*
    - **Rute Bergerak + Inspeksi Visual:** **`29,37` base rendered FPS** (`P99 37,33 ms`, `Max 48,70 ms`, `0` frame `> 50 ms`, `0` frame `> 250 ms`) dibanding baseline `27,74` base FPS (`P99 40,49 ms`, `Max 346,40 ms`), dengan `0` bug visual dan `0` overlay `"MEMUAT PIPELINE"` selama gameplay.
  - **Diuji & Dieliminasi (Tidak Disertakan):** `LARP_THIN_PRIORITY_HOLD=1` (regresi `-2,5 FPS` di CPU hybrid i7-12700F), `LARP_XEFG_ASYNC=1` (crash `DXGI_ERROR_INVALID_CALL` pada XeSS FG 1.3.1 di RTX 3060), dan shader pengganti Opex yang sudah dipensiunkan (bug pakaian hitam/kedip dedaunan di NVIDIA & membatalkan manifest cache).
- **Perbaikan Launcher (`v0.0.9`):**
  - **Saklar Utama 3 Music Player:** Tombol aktif/nonaktif khusus di tab **Mod** untuk mematikan/menyalakan Spotify, Apple Music, dan YouTube Music (`.disabled`) tanpa menghapus file atau konfigurasi.
  - **Dukungan Profil Terisolasi (`--home` / `GARUDA_LAUNCHER_HOME`):** Profil terpisah kini menampilkan `[NamaProfil]` di judul jendela dan menjaga folder mod tetap terisolasi.
  - **Perbaikan Sinkronisasi Mod & Ruang Disk Junction:** Sinkronisasi mod 2-arah kini menghormati file `.asi.disabled` tanpa menyalakannya ulang; pengecekan ruang kosong cache memakai `GetDiskFreeSpaceEx` agar folder junction membaca sisa ruang SSD tujuan secara akurat.
- **Update dari v0.0.3–v0.0.8 Tanpa Recompile Ulang Shader:** `crates/larp-shader/` dan `shader-replace/` tidak disentuh 100% (`0` recompile shader; folder `garuda_engine/cache/` langsung dipakai ulang).

## [0.0.8] - 2026-12-21

- **True 1:1 1080p Native SDR Stability Optimization (Zero Downscale, Zero Visual Loss, Zero Shader Recompile):** Automatically enables ReBAR CPU-mapped GPU Upload Heaps (`LARP_HEAP_DIRECT=1`, `LARP_OBJECT_DIRECT=1`) on Garuda 2.x engines where Windows 11 24H2 + ReBAR are supported (automatic safe fallback on older systems), paired with `LARP_PRESENT_QUEUE=1` and `LARP_REFLEX=off` when Frame Generation is disabled. On an RTX 3060 8 GB + i7-12700F moving/360°-pan route at True 1:1 `1920x1080` Native SDR (no DLSS, no FrameGen, no visual reduction):
  - **Base Rendered FPS:** `31.27 → 34.12–34.73 FPS` (`34.28 FPS` with all music & gameplay mods active)
  - **Lowest 5-second dip (`Min5s`):** `23.4 → 31.0–32.4 FPS` (`+7.6` to `+9.0 FPS`, never dropping below 30 FPS)
  - **Frame pacing:** `P50 29.22 ms`, `P95 31.04–31.61 ms` (down from `35.74 ms`), median frame-to-frame jitter `2.24 → 0.18–0.19 ms`, **`99.54%–99.83%` of frames ≥ 30 FPS** (`3–8` frames `> 33.33 ms` across `1,733–1,751` frames, `0` frames `> 250 ms`).
- **Bluetooth Controller Low-Latency Overhaul (`garuda.exe 2.4.7-garuda` + Launcher):**
  - Engine (`gameinput`): Upgraded GameInput & SDL threads to Win32 `CREATE_WAITABLE_TIMER_HIGH_RESOLUTION` (`2 ms` / `500 Hz` polling, zero busy-wait), `THREAD_PRIORITY_ABOVE_NORMAL`, shrunk Bluetooth PlayStation HID input buffer (`32 → 2` reports) with queue flush, and offloaded blocking Bluetooth rumble/trigger writes onto an async coalesced writer (`16 ms`, instant bypass for stop/release) so BT writes never stall sticks or buttons (`202/202` GameInput unit tests passing).
  - Launcher (`Gamepad.cs`, `MainWindow.cs`): Pauses launcher HID polling while the game is running to eliminate dual-process Bluetooth HID contention, and applies the same 2-report HID buffer limit in launcher UI.
- **LARP More Better (`larp.exe`) Blank White Screen Fix & Full Package Installer:**
  - Automatically hides Windows 11's `50x50` `UAC_InputIndicatorOverlayWnd` / `UAC Input Indicator` overlay on `larp.exe` startup so DXGI attaches cleanly to `sgaWindowClass` (`Americas`) instead of rendering into a hidden 50x50 corner box.
  - Upgraded the one-click LARP More Better installer to the full `141.5 MB` `LarpMoreBetter-0.7.0-hotfix2.zip` (SHA-256 verified) and preserved LMB's own `bin/streamline`, `bin/dlss`, and `bin/fsr` libraries.
  - Prepends `<larp-bin>\mods` to `PATH` when launching `larp.exe`, fixing `AppleMusicVI.asi` Windows `error 126` (`ViceHook.dll` lookup).
- **Automatic 2-Way Mod Sync on Engine Switch (`Garuda` ↔ `LARP More Better`):** Switching engines in **Home** or **Settings** (and before launch) now automatically syncs bundled Music Apps and user `.asi`/Luau mods between `garuda_engine\bin\mods` and `larp_engine\bin\mods` while preserving `.toml`/`.ini` configs and preventing duplicate `vise_loader.dll` / `xinput1_4.dll` loads.
- **Fixed F8 Garuda Music Hub & Upgraded Bundled VISE:** Rewrote `music_hub.luau` to use verified `vise.ui.draw_rect` / `draw_text` / `draw_image` APIs (zero Luau errors, renders real Spotify / Apple Music / YouTube Music icons) and upgraded bundled `vise_core.dll` & `vise-luau.asi`.
- **Zero-Recompile Upgrade from v0.0.3–v0.0.7:** `garuda.exe 2.4.7-garuda` keeps the shader translator (`larp-shader/`) and `shader-replace/` 100% untouched (`translation identity` unchanged), so existing `garuda_engine/cache/` from v0.0.3–v0.0.7 reuses all compiled shaders with **`0` recompile**.

- **Optimasi Stabilitas True 1:1 1080p Native SDR (Tanpa Downscale, Nol Pengurangan Visual, Nol Shader Recompile):** Mengaktifkan otomatis ReBAR GPU Upload Heaps (`LARP_HEAP_DIRECT=1`, `LARP_OBJECT_DIRECT=1`) pada engine Garuda 2.x di sistem Windows 11 24H2 + ReBAR (fallback aman otomatis di PC tanpa ReBAR), dipadukan dengan `LARP_PRESENT_QUEUE=1` dan `LARP_REFLEX=off` saat Frame Generation mati. Hasil uji rute bergerak + pan 360° pada RTX 3060 8 GB + i7-12700F True 1:1 `1920x1080` Native SDR (tanpa DLSS, tanpa FrameGen, tanpa pengurangan visual):
  - **Base Rendered FPS:** `31.27 → 34.12–34.73 FPS` (`34.28 FPS` dengan semua mod musik & gameplay aktif)
  - **Drop terendah per jendela 5 detik (`Min5s`):** `23.4 → 31.0–32.4 FPS` (`+7.6` s/d `+9.0 FPS`, tidak drop di bawah 30 FPS)
  - **Stabilitas frame:** `P50 29.22 ms`, `P95 31.04–31.61 ms` (turun dari `35.74 ms`), jitter antar-frame `2.24 → 0.18–0.19 ms`, **`99.54%–99.83%` frame ≥ 30 FPS** (`3–8` frame `> 33.33 ms` dari `1,733–1,751` frame, `0` frame `> 250 ms`).
- **Perbaikan Input Lag Controller Bluetooth (`garuda.exe 2.4.7-garuda` + Launcher):**
  - Engine (`gameinput`): Beralih ke Win32 `CREATE_WAITABLE_TIMER_HIGH_RESOLUTION` (`2 ms` / `500 Hz`, nol busy-wait), prioritas `AboveNormal`, mengecilkan buffer HID Bluetooth PlayStation (`32 → 2` report) + flush antrean, serta memisahkan penulisan rumble/trigger Bluetooth ke thread asinkron (`16 ms` coalesce, langsung lewat saat stop/release) agar stik tidak pernah delay.
  - Launcher (`Gamepad.cs`, `MainWindow.cs`): Menjeda polling HID launcher otomatis selama game berjalan agar tidak berebut handle Bluetooth HID dengan game.
- **Perbaikan Layar Putih Blank LARP More Better (`larp.exe`) & Installer Penuh:**
  - Otomatis menyembunyikan jendela sistem `50x50` `UAC_InputIndicatorOverlayWnd` / `UAC Input Indicator` di Windows 11 saat `larp.exe` mulai, sehingga swapchain D3D12 langsung menempel ke jendela game `Americas` (tidak lagi blank putih).
  - Unduhan satu klik LARP More Better ditingkatkan ke arsip penuh `141.5 MB` `LarpMoreBetter-0.7.0-hotfix2.zip` (verifikasi SHA-256) dan memakai library `streamline`/`dlss`/`fsr` bawaan LMB.
  - Menambahkan `<larp-bin>\mods` ke `PATH` proses `larp.exe` sehingga `AppleMusicVI.asi` bebas dari error Windows `126`.
- **Sinkronisasi Mod Otomatis 2-Arah Saat Ganti Engine (`Garuda` ↔ `LARP More Better`):** Mengganti engine di **Beranda** atau **Pengaturan** (serta sebelum meluncurkan game) kini otomatis menyinkronkan mod Aplikasi Musik dan mod `.asi`/Luau user antar `garuda_engine\bin\mods` dan `larp_engine\bin\mods` tanpa menimpa konfigurasi `.toml`/`.ini` dan tanpa bentrok `vise_loader.dll`.
- **Perbaikan Menu F8 Garuda Music Hub & Upgrade VISE Bawaan:** Memperbaiki API gambar di `music_hub.luau` (`0` error Luau, menampilkan ikon asli Spotify / Apple Music / YouTube Music) dan memperbarui `vise_core.dll` & `vise-luau.asi`.
- **Update dari v0.0.3–v0.0.7 Tanpa Recompile Ulang Shader:** `garuda.exe 2.4.7-garuda` tidak mengubah translator shader (`larp-shader/`) maupun `shader-replace/`, sehingga cache shader dari v0.0.3–v0.0.7 langsung terpakai ulang dengan **`0` recompile**.

## [0.0.7] - 2026-12-20

- **Mods → Music Apps (Combined Spotify + Apple Music + YouTube Music):** All three apps now run together on the 3D in-game phone menu by default (`All`), or individually (`Spotify`, `Apple Music`, `YouTube Music`, `Off`). Choose which service owns the in-car custom radio station under **Car Radio Station (Combined Mode)**.
- **Zero F8 Collision (Unified F8 Music Hub):** Pressing **F8** with the phone closed now opens a single 3-player **Garuda Music Hub** picker (`1. Spotify`, `2. Apple Music`, `3. YouTube Music`) instead of opening all three overlapping. Direct shortcuts (**Ctrl+F1** Spotify, **Ctrl+F2** / **L1+R1+Up** Apple Music, **Ctrl+F3** YouTube Music) also work. Spotify's sign-in guide is dismissed with **F1** or **R3** (freeing `F6`).
- **Custom Shader Cache Folder & HDD→SSD Detection:** Choose any cache folder in **Settings → Game & Paths**. The launcher automatically detects HDD vs SSD (NVMe/SATA) via Windows storage properties without admin rights, flags HDD cache folders on Home, Auto Setting, and before launch, and offers one-click switching to an SSD.
- **Auto CPU Detection & Fast Incremental Shader Precompile UI:** **Prepare Shaders** now auto-detects CPU cores/threads, RAM, and GPU vendor to pick optimal worker threads (`--jobs`), runs `garuda.exe prepare-shaders` directly, detects already-compiled shaders on disk, compiles **only missing shaders**, and displays a live animated loading/progress card with CPU badge, percentage, and cached vs newly compiled summary.
- **Engine Selector (Garuda Engine vs LARP More Better) & Per-Engine Shader Cache Auto-Detect:** Switch between the bundled **Garuda Engine (`garuda.exe`)** and **LARP More Better (`larp.exe`)** from **Home** or **Settings → Game & Paths** (with one-click SHA-256-verified download of LARP More Better `v0.7.0-hotfix2` or browsing any existing `larp.exe`). Each engine automatically detects and isolates its own shader cache (`garuda_engine/cache` vs `larp_engine/cache` / `%LOCALAPPDATA%\larp\cache`) and precompiler (`prepare-shaders` vs `precompile`) so caches never collide.
- **Zero-Recompile Upgrade from v0.0.3–v0.0.6:** Engine binaries (`garuda.exe`, `garuda-adl.exe`, `garuda-generic.exe`) and `shader-replace/` remain byte-for-byte identical to v0.0.3–v0.0.6, `garuda_engine/cache/` is never included or touched, and music options use `GARUDA_*` variables so the warm pipeline manifest stays intact. Changing resolution also does **not** require recompiling shaders.

- **Mod → Aplikasi Musik (Gabungan Spotify + Apple Music + YouTube Music):** Ketiga aplikasi sekarang bisa berjalan bersamaan di layar ponsel 3D secara default (`Semua`), atau dipilih satu per satu (`Spotify`, `Apple Music`, `YouTube Music`, `Mati`). Pilih layanan yang memakai slot radio mobil di **Stasiun Radio Mobil (Mode Gabungan)**.
- **Tanpa Tabrakan F8 (Menu Gabungan F8):** Menekan **F8** saat ponsel tertutup kini membuka menu **Garuda Music Hub** berisi 3 pilihan player (`1. Spotify`, `2. Apple Music`, `3. YouTube Music`) sehingga tidak saling bertumpuk. Pintasan langsung (**Ctrl+F1** Spotify, **Ctrl+F2** / **L1+R1+Atas** Apple Music, **Ctrl+F3** YouTube Music) juga tersedia. Panduan masuk Spotify ditutup dengan **F1** atau **R3** (tidak bentrok dengan `F6`).
- **Pilih Folder Cache Shader & Deteksi HDD→SSD:** Pilih folder cache shader langsung dari **Pengaturan → Game & Path**. Launcher otomatis mendeteksi apakah folder cache berada di HDD atau SSD (NVMe/SATA) tanpa hak admin, menampilkan peringatan jelas jika di HDD, serta menyediakan tombol satu klik untuk pindah ke SSD.
- **Deteksi CPU Otomatis & Tampilan Loading Precompile Inkremental:** **Prepare Shaders** kini otomatis mendeteksi CPU/thread, RAM, dan GPU untuk menentukan jumlah worker tercepat (`--jobs`), memanggil `garuda.exe prepare-shaders`, mendeteksi shader yang sudah dicompile sebelumnya, **hanya mengcompile shader yang belum ada**, dan menampilkan kartu loading/progres real-time lengkap dengan persentase serta ringkasan shader cached vs baru.
- **Pemilih Engine (Garuda Engine vs LARP More Better) & Auto Deteksi Cache Shader Per-Engine:** Pilih langsung antara **Garuda Engine (`garuda.exe`)** atau **LARP More Better (`larp.exe`)** dari **Beranda** atau **Pengaturan → Game & Path** (lengkap dengan unduh satu klik terverifikasi SHA-256 untuk LARP More Better `v0.7.0-hotfix2` atau pilih file `larp.exe` lokal). Tiap engine otomatis mendeteksi dan memisahkan folder cache shadernya masing-masing (`garuda_engine/cache` vs `larp_engine/cache` / `%LOCALAPPDATA%\larp\cache`) serta perintah precompile-nya agar tidak pernah tercampur.
- **Update dari v0.0.3–v0.0.6 Tanpa Recompile Ulang Shader:** Biner engine (`garuda.exe`, `garuda-adl.exe`, `garuda-generic.exe`) dan folder `shader-replace/` identik 100% dengan v0.0.3–v0.0.6, folder `garuda_engine/cache/` tidak pernah ditimpa, dan konfigurasi musik memakai variabel `GARUDA_*` sehingga manifest pipeline hangat tetap terjaga. Mengganti resolusi juga **tidak** memerlukan recompile ulang shader.

## [0.0.6] - 2026-12-20

- Runtime installation shows an animated progress bar for the active package, its current phase, and a completion count for Install All. Failed packages show a Retry button and retain details in Console.
- Launcher updates show progress on Home and in Tools & Saves. The download shows its percentage when the package size is known, then shows verification and installation while the window stays responsive.
- Home shows the launcher version and the installed engine's version separately. The executable reports the release version in Windows properties, and launcher branding reads hmei7.id.
- The full Windows ZIP is the sole package for fresh installs and automatic updates.

- Instalasi runtime menampilkan progress bar pada paket aktif, tahap pemasangan, dan jumlah paket yang sudah diproses saat memasang sekaligus. Paket yang gagal menampilkan tombol Coba lagi dan detail di Konsol.
- Update launcher menampilkan progres di Beranda dan Backup & Alat. Persentase unduhan ditampilkan saat ukuran paket diketahui, lalu launcher menampilkan tahap verifikasi dan pemasangan.
- Beranda membedakan versi launcher dari versi engine yang dipakai. Properti EXE di Windows menampilkan versi rilis dan merek launcher memakai hmei7.id.
- ZIP Windows lengkap dipakai untuk instalasi baru dan update otomatis.

## [0.0.5] - 2026-12-20

- Fix automatic updates from older launchers that still have the banner or logo open.
- The release notes explain the full Windows ZIP, the smaller launcher-only ZIP, and how to update from the launcher.

- Memperbaiki update otomatis dari launcher lama yang masih membuka file banner atau logo.
- Catatan rilis menjelaskan pilihan ZIP Windows lengkap, ZIP khusus launcher, dan cara update dari EXE.

## [0.0.4] - 2026-12-20

- New GitHub installations open in English with Indonesian game translation off by default. Existing language and subtitle choices are preserved.
- The launcher automatically identifies DualShock 4 over USB and Bluetooth. When an Xbox controller is also connected, use either controller to take over launcher navigation.
- README in English and Bahasa Indonesia.
- Update availability appears on Home. After an automatic update, the launcher shows the changelog once on restart.
- Runtime downloads are verified before replacing files. The launcher reports failed packages in the status bar.
- Garuda Mod ships disabled on fresh installs. Enable it in Mods to open the English F4 menu. ViceHook stays available.

- Instalasi baru dari GitHub dibuka dalam bahasa Inggris dengan terjemahan game Indonesia nonaktif secara bawaan. Pilihan bahasa dan subtitle yang sudah disimpan tetap berlaku.
- Launcher otomatis mengenali DualShock 4 melalui USB dan Bluetooth. Jika controller Xbox juga terhubung, gunakan salah satu controller untuk mengambil alih navigasi launcher.
- README tersedia dalam bahasa Inggris dan Bahasa Indonesia.
- Notifikasi update muncul di Beranda. Setelah update otomatis, launcher menampilkan changelog sekali saat dibuka kembali.
- Semua file runtime diverifikasi sebelum mengganti instalasi. Kegagalan pemasangan muncul di status launcher.
- Garuda Mod nonaktif pada instalasi baru. Aktifkan di tab Mod untuk membuka menu F4 berbahasa Inggris. ViceHook tetap aktif.

## [0.0.3] - 2026-12-20

- **Auto Setting** menampilkan status ukuran chunk geometri untuk Garuda pada RTX 3060 8 GB. Override 4 MiB memunculkan peringatan dan petunjuk untuk kembali ke pemilihan otomatis.
- Pada segmen 1080p DLSS Quality dengan beban draw sebanding, 2 MiB dan 4 MiB menghasilkan 31,35 dan 32,17 FPS dasar. Waktu tunggu antrean copy hampir sama (3,30 dan 3,23 ms per frame). P99 terburuk per blok 5 detik naik dari 48,0 ke 57,5 ms dengan 4 MiB. Adegan pada segmen kedua berbeda, sehingga selisih FPS di sana belum dapat dikaitkan dengan ukuran chunk.
- Engine 2.4.6 tetap memilih ukuran chunk otomatis. Pengguna v0.0.2 menerima paket update kecil launcher.

## [0.0.2] - 2026-12-19

### Gambar bersih saat kamera berpindah shot

- **Engine GARUDA 2.4.6:** saat kamera cutscene berpindah shot atau melompat jauh, upscaler (DLSS / XeSS / FSR) dan
  Frame Generation (termasuk XeSS FG) kini mulai dari awal. Sisa gambar shot sebelumnya tidak lagi membayang
  (ghosting/smear) di frame pertama shot baru.
  - Game biasanya mengirim sinyal reset sendiri, tetapi tidak di setiap potongan kamera. Engine kini juga mendeteksi
    potongan dari lompatan kamera antar-frame.
  - Saat bermain hanya lompatan yang mustahil bagi kamera yang dihitung (lebih dari 12 m dalam satu frame, atau berputar
    lebih dari 60°), jadi gerakan cepat dan mengemudi kencang tidak terpengaruh. Di dalam cutscene perpindahan shot
    dideteksi lebih teliti.
  - Tidak ada biaya FPS (satu perbandingan kamera per frame). Bisa dimatikan dengan `LARP_CAMERA_CUT_RESET=0`.
- Hanya perubahan exe: shader tidak dikompilasi ulang.

### Diaudit, tidak diubah

- Pemadatan tekstur saat menyetir cepat dan decoder audio XMA: perbaikan yang sama sudah ada di engine.
- Upload buffer objek per bagian 4 KiB: di PC uji salinan per frame hanya ±0,8 MB (paling banyak 1,7 MB, ≤ 0,6 ms) dan
  tidak ada hitch yang berasal dari salinan, jadi tidak ada yang bisa dihemat.

## [0.0.1] - 2026-12-19

Rilis pertama di repositori baru. Penomoran versi dimulai lagi dari 0.0.1; isinya mencakup semua fitur rilis
sebelumnya (2026.12.19 sampai 2026.12.19.10).

> **Pengguna launcher 2026.12.19.x:** launcher lama tidak akan menawarkan versi ini lewat update otomatis karena nomor
> versinya kini lebih kecil. Unduh `Garuda-Launcher-0.0.1-win64.zip` sekali secara manual dan ekstrak di atas folder
> lama. Save, cache shader, dan setting tidak ikut terhapus. Mulai versi ini, update berikutnya terpasang otomatis
> lagi.

### Nama baru

- Nama produk menjadi **Garuda | hmei7.id**: judul jendela game, info file
  `garuda.exe`, banner dan kredit Garuda Mod.
- Launcher tetap mengenali engine lama yang masih memakai nama sebelumnya.

### Engine GARUDA 2.4.5 (basis VODKA v0.8.0)

- **Port VODKA v0.8.0** dengan semua patch Garuda: subtitle Indonesia, XeSS Frame Generation, fence-cap Frame
  Generation, batas cache shader NVIDIA, overlay F9 yang hanya menampilkan FPS FG.
  - Tuning memori untuk kartu 8 GB, pipeline workers untuk startup yang sudah hangat, Reflex lebih pintar saat CPU
    menjadi batas, overhead CPU lebih kecil, DirectStorage yang lebih tahan error, log DRED lebih lengkap.
  - Hasil uji (RTX 3060 8 GB): FPS sama; frame terlama turun dari 210–827 ms ke 58–151 ms; p99 dari 107–160 ms ke
    49–64 ms; masuk dunia 16 detik lebih cepat; VRAM maksimum ±100 MB lebih hemat.
- **Keluar ke desktop** dari menu engine **F10 → Display → Game** (tekan dua kali), bahasa Indonesia/Inggris, tanpa
  mod. Save yang sedang ditulis diselesaikan dulu. Terinspirasi oleh NativeQuit (0xAuro, GPL-3.0).
- **Hujan terlihat jelas**: `LARP_RAIN_MIN` menetapkan intensitas minimum butiran hujan selama cuaca game sedang hujan
  (gerimis bawaan 0,2 hampir tak terlihat). Cuaca kering tetap kering; misi dan cutscene tidak disentuh.
- **Terjemahan tanpa restart**: kamus subtitle Indonesia (`lang/id-ID/*.json`) dibaca ulang otomatis 3–6 detik setelah
  file-nya berubah (±20 ms). Bisa dimatikan dengan `LARP_LANG_RELOAD=0`.
- **Perbaikan bug versi game 1.0.2.1** (aktif secara default, bisa dimatikan di setting engine):
  - Perbaikan Hujan (`LARP_RAIN_FIX`): butiran hujan yang hilang saat bebas berkeliaran turun lagi.
  - Perbaikan Cuaca Dinamis (`LARP_WEATHER_FIX`, 7 perbaikan komunitas dari sov87): cuaca dan musim tidak macet.
  - Pengaman Crash Parasut (`LARP_PARACHUTE_GUARD`): memulihkan crash tahap terjun payung, tanpa biaya FPS.
- Overlay F9/F10, judul jendela, dan pesan error Direct3D bermerek GARUDA; tema HUD default Merah Garuda.
- Dua build: generik `x86-64-v3` (`bin\garuda.exe`, `cpu\garuda-generic.exe`) dan Alder Lake+ (`cpu\garuda-adl.exe`).
- Mengganti exe tidak mengompilasi ulang shader; hanya indeks pipeline kecil (±3 MB) yang disusun ulang saat pertama
  dibuka.

### Launcher

- **Tab Auto Setting**: deteksi CPU, RAM, GPU, layar, Windows, HAGS, power plan, dan disk cache; pemeriksaan
  Anti-Stutter yang diperbaiki otomatis (cache shader NVIDIA **Unlimited** + bit shader heap, cache DirectX, mode
  kompatibilitas, GPU pilihan, build CPU); rekomendasi setting per hardware dengan alasannya. CLI: `--autotune`,
  `--autotune-apply`, `--autotune-fix`.
- **Profil konsol** Series S, Series X, dan PS5 Pro (port dari VODKA v0.8.0). Ray Reconstruction tidak pernah
  dinyalakan otomatis di kartu < 12 GB.
- **Konten DLC milik Anda**: toggle Ultimate Edition dan Vice City Pack (`LARP_OWNED`).
- **Kekuatan Hujan**: Asli game / **Jelas (default)** / Deras.
- **Update otomatis dari GitHub**, bertanda tangan digital (RSA-3072): hanya rilis yang tanda tangannya cocok yang
  dipasang; paket kecil (±1 MB) jika engine tidak berubah; rollback ke versi sebelumnya; folder terproteksi meminta
  izin Administrator sekali. CLI: `--update-check`, `--update-apply`, `--update-rollback`.
- **Cek Engine** (tab Backup & Alat, `--engine-check`): menjalankan engine sebentar (diminimize, dimute, tanpa save)
  dan melaporkan hujan, cuaca, parasut, DLC, kamus subtitle, cache, dan error.
- **Log engine permanen** di `%LOCALAPPDATA%\GarudaLauncher\engine-logs` (3 terakhir).
- DLL weather-fix lama untuk engine AMER dinonaktifkan otomatis pada engine 2.x (memblokir perbaikan bawaan).
- 21 setting `settings.ini` lama diganti ke nama barunya sehingga berfungsi lagi; 7 setting tak terpakai dihapus.
- Ikon asli Windows (Segoe Fluent Icons) di seluruh UI; petunjuk tombol controller digambar sebagai tombol asli
  (PlayStation/Xbox); tombol Cek Update di Beranda.
- Build rilis (`-Define GARUDA_RELEASE`): data di `%LOCALAPPDATA%\GarudaLauncher`, engine hanya dicari di samping
  launcher.

### Mod dan bahasa

- **Garuda Mod 0.12.0** (menu F4) + ViceHook 0.3.5, menu bawaan Bahasa Indonesia.
- Paket subtitle dan teks Indonesia `id-ID.lpack` (cekcokGG v0.6.8, 650.331 entri).

### Diketahui

- Jalan pertama mengompilasi shader sekali (15–25 menit).
- Profil PS5 Pro berat di kartu 8 GB (sekitar −33% FPS).
- Pantulan kaca ray tracing tidak menampilkan badan dan baju Jason (sama seperti di VODKA).
- Dukungan AMD Radeon masih eksperimental, sama seperti VODKA.
