mod commands;
mod handshake;
#[cfg(target_os = "macos")]
mod menu;
mod sidecar;
mod token;
mod tray;
#[cfg(windows)]
mod webview;
mod window;

use tauri::{RunEvent, WindowEvent};

pub fn run() {
    let builder = tauri::Builder::default()
        .plugin(tauri_plugin_single_instance::init(|app, _, _| window::show(app)))
        .plugin(tauri_plugin_shell::init())
        .plugin(tauri_plugin_notification::init())
        .plugin(tauri_plugin_dialog::init())
        .manage(sidecar::HostState::default())
        .invoke_handler(tauri::generate_handler![commands::host_connection]);

    #[cfg(target_os = "macos")]
    let builder = builder
        .menu(|app| menu::build(app))
        .on_menu_event(|app, event| menu::forward(app, event.id().as_ref()));

    builder
        .setup(|app| {
            #[cfg(windows)]
            webview::configure(app.handle())?;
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
