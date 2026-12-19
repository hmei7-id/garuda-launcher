//! Garuda weather fix: VODKA's port of the community dynamic-weather & season fixes
//! (sov87/larp-weather-fix, LarpCity PR #3715; GPL-3.0-or-later) as a DLL the AMER engine
//! loads from its `mods\` folder.
//!
//! AMER loads `mods\` before it maps the title, so a thread of ours waits for the title image
//! (`game_scarlett_master.exe`, found in memory by its PE header: same TimeDateStamp and
//! SizeOfImage as the file in `LARP_GAME_DIR`), waits until the loader has given its code
//! page its final protection, checks the eleven weather sites byte for byte and only then
//! places the 1 patch + 10 detours (all or nothing, see `weather::install`). Opt-in:
//! `GARUDA_WEATHER_FIX=1` or `LARP_WEATHER_FIX=1`; otherwise it does nothing at all.
#![allow(clippy::missing_safety_doc)]

mod detour;
mod table;
mod tls;
mod tracing;
mod weather;

use std::ffi::c_void;
use std::time::{Duration, Instant};
use windows_sys::Win32::Foundation::HINSTANCE;
use windows_sys::Win32::System::Memory::{
    MEM_COMMIT, MEMORY_BASIC_INFORMATION, PAGE_EXECUTE, PAGE_EXECUTE_READ, PAGE_EXECUTE_READWRITE,
    PAGE_EXECUTE_WRITECOPY, PAGE_GUARD, PAGE_NOACCESS, VirtualQuery,
};

const DLL_PROCESS_ATTACH: u32 = 1;

fn enabled() -> bool {
    ["GARUDA_WEATHER_FIX", "LARP_WEATHER_FIX"].iter().any(|k| std::env::var(k).is_ok_and(|v| v.trim() == "1"))
}

/// (TimeDateStamp, SizeOfImage) of the title's file.
fn title_identity() -> Option<(u32, u32)> {
    let dir = std::env::var("LARP_GAME_DIR").ok()?;
    let b = std::fs::read(std::path::Path::new(&dir).join("game_scarlett_master.exe")).ok()?;
    let pe = u32::from_le_bytes(b.get(0x3c..0x40)?.try_into().ok()?) as usize;
    if b.get(pe..pe + 4)? != b"PE\0\0" {
        return None;
    }
    let stamp = u32::from_le_bytes(b.get(pe + 8..pe + 12)?.try_into().ok()?);
    let size = u32::from_le_bytes(b.get(pe + 24 + 56..pe + 24 + 60)?.try_into().ok()?);
    Some((stamp, size))
}

fn query(addr: usize) -> Option<MEMORY_BASIC_INFORMATION> {
    let mut mbi: MEMORY_BASIC_INFORMATION = unsafe { std::mem::zeroed() };
    // SAFETY: a query of our own address space.
    let n = unsafe { VirtualQuery(addr as *const c_void, &mut mbi, std::mem::size_of::<MEMORY_BASIC_INFORMATION>()) };
    (n != 0).then_some(mbi)
}

fn readable(p: u32) -> bool {
    p & (PAGE_NOACCESS | PAGE_GUARD) == 0 && p != 0
}

fn executable(p: u32) -> bool {
    p & (PAGE_EXECUTE | PAGE_EXECUTE_READ | PAGE_EXECUTE_READWRITE | PAGE_EXECUTE_WRITECOPY) != 0
}

/// The base of a mapped image with the title's identity, laid out as an image (its eleven
/// weather sites at their RVAs), if there is one now.
fn find_title(stamp: u32, size: u32) -> Option<usize> {
    let mut addr = 0x10000usize;
    while addr < 0x7FFF_FFFF_0000 {
        let mbi = query(addr)?;
        let base = mbi.BaseAddress as usize;
        let next = base + mbi.RegionSize.max(0x1000);
        if mbi.State == MEM_COMMIT && readable(mbi.Protect) && mbi.RegionSize >= 0x1000 {
            // SAFETY: committed, readable memory of at least a page.
            let head = unsafe { std::slice::from_raw_parts(base as *const u8, 0x1000) };
            if &head[..2] == b"MZ" {
                let pe = u32::from_le_bytes(head[0x3c..0x40].try_into().unwrap()) as usize;
                if pe + 24 + 60 <= 0x1000
                    && &head[pe..pe + 4] == b"PE\0\0"
                    && u32::from_le_bytes(head[pe + 8..pe + 12].try_into().unwrap()) == stamp
                    && u32::from_le_bytes(head[pe + 24 + 56..pe + 24 + 60].try_into().unwrap()) == size
                    && sites_match(base)
                {
                    return Some(base);
                }
            }
        }
        addr = next;
    }
    None
}

/// Whether the eleven weather sites read as the table has them (readable pages only).
fn sites_match(base: usize) -> bool {
    let w = table::WEATHER;
    let sites: [(usize, &[u8]); 11] = [
        (w.overtime_persist_patch.rva, w.overtime_persist_patch.old),
        (w.clear_weather_persist.rva, w.clear_weather_persist.entry),
        (w.reset_weather_overrides.rva, w.reset_weather_overrides.entry),
        (w.find_weather_in_season.rva, w.find_weather_in_season.entry),
        (w.handoff_to_dynamic.rva, w.handoff_to_dynamic.entry),
        (w.eval_offset_hours.rva, w.eval_offset_hours.entry),
        (w.get_prev_day_pattern.rva, w.get_prev_day_pattern.entry),
        (w.update_dynamic.rva, w.update_dynamic.entry),
        (w.update_overtime.rva, w.update_overtime.entry),
        (w.weather_clock_save.rva, w.weather_clock_save.entry),
        (w.weather_clock_load.rva, w.weather_clock_load.entry),
    ];
    sites.iter().all(|&(rva, want)| {
        let at = base + rva;
        match (query(at), query(at + want.len() - 1)) {
            (Some(a), Some(b)) if a.State == MEM_COMMIT && b.State == MEM_COMMIT && readable(a.Protect) && readable(b.Protect) => {
                // SAFETY: both ends committed and readable.
                (unsafe { std::slice::from_raw_parts(at as *const u8, want.len()) }) == want
            }
            _ => false,
        }
    })
}

fn worker() {
    let Some((stamp, size)) = title_identity() else {
        tracing::warn!("weather: the title's file was not found (LARP_GAME_DIR); nothing done");
        return;
    };
    tracing::info!("weather: waiting for the title image (stamp {stamp:#x}, size {size:#x})");
    let started = Instant::now();
    let site = table::WEATHER.update_dynamic.rva;
    while started.elapsed() < Duration::from_secs(600) {
        if let Some(base) = find_title(stamp, size) {
            // The loader writes relocations and its own hooks first, then gives the code its
            // final protection: wait for an executable code page, then a moment more.
            let ready = Instant::now();
            while ready.elapsed() < Duration::from_secs(30) {
                if query(base + site).is_some_and(|m| executable(m.Protect)) {
                    break;
                }
                std::thread::sleep(Duration::from_millis(5));
            }
            std::thread::sleep(Duration::from_millis(250));
            if !sites_match(base) {
                tracing::warn!("weather: the title's weather sites changed while it was being prepared; nothing done");
                return;
            }
            tracing::info!(
                "weather: title image at {base:#x} after {:.2}s; installing",
                started.elapsed().as_secs_f32()
            );
            weather::install(base);
            return;
        }
        std::thread::sleep(Duration::from_millis(5));
    }
    tracing::warn!("weather: the title image did not appear in 600 s; nothing done");
}

#[unsafe(no_mangle)]
pub extern "system" fn DllMain(_module: HINSTANCE, reason: u32, _reserved: *mut c_void) -> i32 {
    if reason == DLL_PROCESS_ATTACH && enabled() {
        // A thread of ours does the waiting: the loader lock is released before it runs.
        let _ = std::thread::Builder::new().name("garuda-weather-fix".into()).spawn(worker);
    }
    1
}
