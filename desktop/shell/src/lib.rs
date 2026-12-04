mod commands;
mod handshake;
mod menu;
mod sidecar;
mod token;
mod tray;
mod window;

use tauri::{RunEvent, WindowEvent};

pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_shell::init())
        .plugin(tauri_plugin_notification::init())
        .plugin(tauri_plugin_dialog::init())
        .manage(sidecar::HostState::default())
        .invoke_handler(tauri::generate_handler![commands::host_connection])
        .menu(|app| menu::build(app))
        .on_menu_event(|app, event| menu::forward(app, event.id().as_ref()))
        .setup(|app| {
            tray::create(app.handle())?;
            sidecar::start(app.handle())?;
            Ok(())
        })
        .on_window_event(|window, event| {
            if let WindowEvent::CloseRequested { api, .. } = event {
                api.prevent_close();
                let _ = window.hide();
            }
        })
        .build(tauri::generate_context!())
        .expect("the Laneforge app could not be built")
        .run(|app, event| match event {
            #[cfg(target_os = "macos")]
            RunEvent::Reopen { .. } => window::show(app),
            RunEvent::Exit => sidecar::stop(app),
            _ => {}
        });
}
