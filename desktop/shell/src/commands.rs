use tauri::{AppHandle, State};

use crate::sidecar::{HostConnection, HostState};

#[tauri::command]
pub fn host_connection(state: State<'_, HostState>) -> Option<HostConnection> {
    state.connection()
}

#[tauri::command]
pub fn restart_app(app: AppHandle) {
    app.restart();
}

#[tauri::command]
pub fn quit_app(app: AppHandle) {
    app.exit(0);
}
