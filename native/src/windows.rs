use std::ffi::OsString;
use std::io;
use std::os::windows::ffi::OsStringExt;
use std::path::PathBuf;
use std::ptr::{null, null_mut};
use std::slice;

use windows_sys::Win32::Foundation::{ERROR_GEN_FAILURE, ERROR_INVALID_PARAMETER, LocalFree};
use windows_sys::Win32::Security::Cryptography::{
    CRYPT_INTEGER_BLOB, CRYPTPROTECT_UI_FORBIDDEN, CryptProtectData, CryptUnprotectData,
};
use zeroize::Zeroize;

#[unsafe(no_mangle)]
unsafe extern "C" fn cc_dpapi(
    input: *mut u8,
    length: u32,
    decrypt: i32,
    output: *mut CRYPT_INTEGER_BLOB,
) -> u32 {
    if output.is_null() || (input.is_null() && length != 0) {
        return ERROR_INVALID_PARAMETER;
    }

    // The managed caller pins the input and provides writable output storage for the call.
    let input = CRYPT_INTEGER_BLOB {
        cbData: length,
        pbData: input,
    };
    unsafe {
        output.write(CRYPT_INTEGER_BLOB {
            cbData: 0,
            pbData: null_mut(),
        });
        let ok = if decrypt != 0 {
            CryptUnprotectData(
                &input,
                null_mut(),
                null(),
                null(),
                null(),
                CRYPTPROTECT_UI_FORBIDDEN,
                output,
            )
        } else {
            CryptProtectData(
                &input,
                null(),
                null(),
                null(),
                null(),
                CRYPTPROTECT_UI_FORBIDDEN,
                output,
            )
        };
        if ok == 0 {
            win_error(io::Error::last_os_error())
        } else {
            0
        }
    }
}

#[unsafe(no_mangle)]
unsafe extern "C" fn cc_free_dpapi_buffer(data: *mut u8, length: u32) {
    if !data.is_null() {
        // Only called with buffers allocated by DPAPI. Clear the buffer before releasing it.
        unsafe {
            slice::from_raw_parts_mut(data, length as usize).zeroize();
            LocalFree(data.cast());
        }
    }
}

#[unsafe(no_mangle)]
unsafe extern "C" fn cc_replace_config(
    path: *const u16,
    path_length: u32,
    bytes: *const u8,
    length: u32,
) -> u32 {
    if path.is_null() || path_length == 0 || bytes.is_null() || length == 0 {
        return ERROR_INVALID_PARAMETER;
    }

    // Both buffers stay valid for the call. The configuration already has an encrypted password.
    let path = unsafe { slice::from_raw_parts(path, path_length as usize) };
    if path.contains(&0) {
        return ERROR_INVALID_PARAMETER;
    }
    let destination = PathBuf::from(OsString::from_wide(path));
    let contents = unsafe { slice::from_raw_parts(bytes, length as usize) };
    super::replace_config(&destination, contents).map_or_else(win_error, |()| 0)
}

fn win_error(error: io::Error) -> u32 {
    error
        .raw_os_error()
        .map_or(ERROR_GEN_FAILURE, |code| code as u32)
}
