//! A small stand-in for the `tracing` macros the ported code uses: lines go to
//! `%LOCALAPPDATA%\garuda\logs\weather-fix.log` (debug and up; trace is dropped).

use std::io::Write;
use std::sync::Mutex;

static FILE: Mutex<Option<std::fs::File>> = Mutex::new(None);

pub(crate) fn write(level: &str, msg: String) {
    let mut f = FILE.lock().unwrap_or_else(|e| e.into_inner());
    if f.is_none() {
        let dir = std::env::var("LOCALAPPDATA").map(|d| std::path::PathBuf::from(d).join("garuda").join("logs"));
        if let Ok(dir) = dir {
            let _ = std::fs::create_dir_all(&dir);
            *f = std::fs::OpenOptions::new().create(true).append(true).open(dir.join("weather-fix.log")).ok();
        }
    }
    if let Some(file) = f.as_mut() {
        let t = std::time::SystemTime::now().duration_since(std::time::UNIX_EPOCH).map(|d| d.as_secs()).unwrap_or(0);
        let _ = writeln!(file, "{t} {level} {msg}");
    }
}

macro_rules! log_trace { ($($t:tt)*) => {{}}; }
macro_rules! log_debug { ($($t:tt)*) => { $crate::tracing::write("DEBUG", format!($($t)*)) }; }
macro_rules! log_info { ($($t:tt)*) => { $crate::tracing::write("INFO", format!($($t)*)) }; }
macro_rules! log_warn { ($($t:tt)*) => { $crate::tracing::write("WARN", format!($($t)*)) }; }
macro_rules! log_error { ($($t:tt)*) => { $crate::tracing::write("ERROR", format!($($t)*)) }; }
pub(crate) use log_debug as debug;
pub(crate) use log_error as error;
pub(crate) use log_info as info;
pub(crate) use log_trace as trace;
pub(crate) use log_warn as warn;
