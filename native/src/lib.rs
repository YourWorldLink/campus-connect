use std::fs;
use std::io::{self, Write};
use std::path::Path;

#[cfg(windows)]
mod windows;

fn replace_config(path: &Path, contents: &[u8]) -> io::Result<()> {
    let directory = path
        .parent()
        .filter(|parent| !parent.as_os_str().is_empty())
        .ok_or_else(|| io::Error::new(io::ErrorKind::InvalidInput, "missing config directory"))?;
    fs::create_dir_all(directory)?;
    let mut file = tempfile::Builder::new()
        .prefix(".campus-connect-")
        .suffix(".tmp")
        .tempfile_in(directory)?;
    file.write_all(contents)?;
    file.as_file().sync_all()?;
    file.persist(path)?;
    Ok(())
}

#[unsafe(no_mangle)]
extern "C" fn cc_retry_delay_seconds(attempt: u32) -> u32 {
    (5 << attempt.saturating_sub(1).min(4)).min(60)
}

#[unsafe(no_mangle)]
extern "C" fn cc_retry_expired(elapsed_seconds: f64) -> i32 {
    i32::from(elapsed_seconds > 30.0 * 60.0)
}

#[unsafe(no_mangle)]
extern "C" fn cc_wait_for_startup_wifi(elapsed_seconds: f64) -> i32 {
    i32::from(elapsed_seconds < 2.0 * 60.0)
}

#[unsafe(no_mangle)]
extern "C" fn cc_should_connect(
    preview: i32,
    autostart: i32,
    auto_connect: i32,
    has_credentials: i32,
) -> i32 {
    i32::from(preview == 0 && has_credentials != 0 && (autostart != 0 || auto_connect != 0))
}

#[unsafe(no_mangle)]
extern "C" fn cc_should_reconnect(
    enabled: i32,
    armed: i32,
    scope: i32,
    consecutive_failures: i32,
) -> i32 {
    // Scope values are shared with CampusConnect.NetworkScope.
    i32::from(enabled != 0 && armed != 0 && matches!(scope, 0 | 1) && consecutive_failures >= 2)
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn failed_replacement_cleans_up_staged_file() -> io::Result<()> {
        let directory = tempfile::tempdir()?;
        let destination = directory.path().join("settings.json");
        fs::create_dir(&destination)?;

        assert!(replace_config(&destination, b"example").is_err());
        assert!(destination.is_dir());
        assert_eq!(fs::read_dir(directory.path())?.count(), 1);
        Ok(())
    }
}
