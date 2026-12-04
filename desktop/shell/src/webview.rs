use tauri::webview::PlatformWebview;
use tauri::{AppHandle, Manager};
use webview2_com::Microsoft::Web::WebView2::Win32::ICoreWebView2Settings3;
use windows::core::Interface;

use crate::window::MAIN_WINDOW;

const BROWSER_ACCELERATOR_KEYS: bool = cfg!(debug_assertions);

pub fn configure(app: &AppHandle) -> tauri::Result<()> {
    let Some(window) = app.get_webview_window(MAIN_WINDOW) else {
        return Ok(());
    };
    window.with_webview(|webview| {
        if let Err(error) = set_browser_accelerator_keys(&webview, BROWSER_ACCELERATOR_KEYS) {
            eprintln!("[webview] browser accelerator keys could not be configured: {error}");
        }
    })
}

fn set_browser_accelerator_keys(webview: &PlatformWebview, enabled: bool) -> windows::core::Result<()> {
    unsafe {
        let settings = webview.controller().CoreWebView2()?.Settings()?;
        settings.cast::<ICoreWebView2Settings3>()?.SetAreBrowserAcceleratorKeysEnabled(enabled.into())
    }
}
