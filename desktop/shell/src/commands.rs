use tauri::State;

use crate::sidecar::{HostConnection, HostState};

#[tauri::command]
pub fn host_connection(state: State<'_, HostState>) -> Option<HostConnection> {
    state.connection()
}
