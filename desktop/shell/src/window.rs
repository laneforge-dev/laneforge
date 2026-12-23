use std::sync::atomic::{AtomicBool, Ordering};

use tauri::{AppHandle, Manager, Webview, Window};

pub const MAIN_WINDOW: &str = "main";

#[derive(Default)]
pub struct FullScreen(AtomicBool);

impl FullScreen {
    fn has_ended(&self, active: bool) -> bool {
        self.0.swap(active, Ordering::Relaxed) && !active
    }
}

pub fn show(app: &AppHandle) {
    if let Some(window) = app.get_webview_window(MAIN_WINDOW) {
        let _ = window.show();
        let _ = window.unminimize();
        let _ = window.set_focus();
    }
}

pub fn refocus_after_full_screen(window: &Window) {
    let Ok(active) = window.is_fullscreen() else {
        return;
    };
    if !window.state::<FullScreen>().has_ended(active) {
        return;
    }
    if let Some(webview_window) = window.get_webview_window(window.label()) {
        let webview: &Webview = webview_window.as_ref();
        let _ = webview.set_focus();
    }
}

#[cfg(test)]
mod tests {
    use super::FullScreen;

    #[test]
    fn has_ended_should_be_true_once_when_full_screen_is_left() {
        let full_screen = FullScreen::default();

        assert!(!full_screen.has_ended(true));
        assert!(full_screen.has_ended(false));
        assert!(!full_screen.has_ended(false));
    }

    #[test]
    fn has_ended_should_be_false_when_a_normal_window_is_resized() {
        assert!(!FullScreen::default().has_ended(false));
    }
}
