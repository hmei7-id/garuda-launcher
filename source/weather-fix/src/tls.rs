//! Pages of ours within rel32 reach of title code, for the detours' relays (VODKA
//! `crates/larp-loader/src/tls.rs` `near` / `near_block`, GPL-3.0).

use std::ffi::c_void;
use windows_sys::Win32::System::Memory::{MEM_COMMIT, MEM_RESERVE, PAGE_READWRITE, VirtualAlloc};

pub(crate) fn near(base: usize, size: usize) -> Result<*mut u8, ()> {
    near_block(base, size, 4096)
}

pub(crate) fn near_block(base: usize, size: usize, len: usize) -> Result<*mut u8, ()> {
    const GRANULE: usize = 0x1_0000;
    if size >= 1 << 30 {
        return Err(());
    }
    let above = (base + size).next_multiple_of(GRANULE);
    for k in 0..(1usize << 14) {
        for hint in [base.checked_sub(len.next_multiple_of(GRANULE) + k * GRANULE), Some(above + k * GRANULE)] {
            let Some(hint) = hint else { continue };
            // SAFETY: a fresh allocation at a free address, or null.
            let p = unsafe { VirtualAlloc(hint as *const c_void, len, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE) };
            if !p.is_null() {
                return Ok(p.cast());
            }
        }
    }
    Err(())
}
