use tauri::menu::{Menu, MenuItemBuilder, PredefinedMenuItem, SubmenuBuilder};
use tauri::{AppHandle, Emitter, Wry};

const PREFIX: &str = "menu.";
const MENU_EVENT: &str = "menu";

pub fn build(app: &AppHandle) -> tauri::Result<Menu<Wry>> {
    let item = |id: &str, label: &str, accelerator: &str| {
        MenuItemBuilder::with_id(format!("{PREFIX}{id}"), label)
            .accelerator(accelerator)
            .build(app)
    };

    let app_menu = SubmenuBuilder::new(app, "Laneforge")
        .item(&PredefinedMenuItem::about(app, Some("About Laneforge"), None)?)
        .separator()
        .item(&item("settings", "Settings…", "CmdOrCtrl+,")?)
        .separator()
        .item(&PredefinedMenuItem::services(app, None)?)
        .separator()
        .item(&PredefinedMenuItem::hide(app, None)?)
        .item(&PredefinedMenuItem::hide_others(app, None)?)
        .item(&PredefinedMenuItem::show_all(app, None)?)
        .separator()
        .item(&PredefinedMenuItem::quit(app, Some("Quit Laneforge"))?)
        .build()?;

    let file_menu = SubmenuBuilder::new(app, "File")
        .item(&item("new-lane", "New Lane…", "CmdOrCtrl+N")?)
        .item(&item("add-repository", "Add Repository…", "CmdOrCtrl+Shift+O")?)
        .item(&MenuItemBuilder::with_id(format!("{PREFIX}scan-folder"), "Scan a Folder for Repositories…").build(app)?)
        .item(&MenuItemBuilder::with_id(format!("{PREFIX}import-sessions"), "Import Sessions…").build(app)?)
        .separator()
        .item(&PredefinedMenuItem::close_window(app, None)?)
        .build()?;

    let edit_menu = SubmenuBuilder::new(app, "Edit")
        .undo()
        .redo()
        .separator()
        .cut()
        .copy()
        .paste()
        .select_all()
        .build()?;

    let view_menu = SubmenuBuilder::new(app, "View")
        .item(&item("cockpit", "Cockpit", "CmdOrCtrl+0")?)
        .item(&item("needs-you", "Needs You", "CmdOrCtrl+I")?)
        .item(&item("repositories", "Repositories", "CmdOrCtrl+R")?)
        .separator()
        .item(&item("costs", "Costs", "CmdOrCtrl+Shift+C")?)
        .item(&MenuItemBuilder::with_id(format!("{PREFIX}optimization"), "Optimization").build(app)?)
        .separator()
        .item(&item("command-menu", "Go To…", "CmdOrCtrl+K")?)
        .item(&item("toggle-sidebar", "Toggle Sidebar", "CmdOrCtrl+Alt+S")?)
        .separator()
        .item(&PredefinedMenuItem::fullscreen(app, None)?)
        .build()?;

    let agent_menu = SubmenuBuilder::new(app, "Agent")
        .item(&item("send-prompt", "Send Prompt", "CmdOrCtrl+Enter")?)
        .item(&item("stop-agent", "Stop Agent", "CmdOrCtrl+.")?)
        .build()?;

    let window_menu = SubmenuBuilder::new(app, "Window")
        .item(&PredefinedMenuItem::minimize(app, None)?)
        .item(&PredefinedMenuItem::maximize(app, Some("Zoom"))?)
        .build()?;

    Menu::with_items(app, &[&app_menu, &file_menu, &edit_menu, &view_menu, &agent_menu, &window_menu])
}

pub fn forward(app: &AppHandle, id: &str) {
    if let Some(command) = command_of(id) {
        let _ = app.emit(MENU_EVENT, command);
    }
}

fn command_of(id: &str) -> Option<&str> {
    id.strip_prefix(PREFIX)
}

#[cfg(test)]
mod tests {
    use super::command_of;

    #[test]
    fn command_of_should_strip_prefix_when_item_belongs_to_app_menu() {
        assert_eq!(command_of("menu.new-lane"), Some("new-lane"));
    }

    #[test]
    fn command_of_should_return_none_when_item_belongs_to_tray() {
        assert_eq!(command_of("quit"), None);
    }
}
