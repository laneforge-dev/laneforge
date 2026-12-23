use objc2::MainThreadMarker;
use objc2_app_kit::{NSApplication, NSMenu};
use tauri::menu::{Menu, MenuItemBuilder, PredefinedMenuItem, SubmenuBuilder};
use tauri::{AppHandle, Emitter, Wry};

const PREFIX: &str = "menu.";
const MENU_EVENT: &str = "menu";
const SLASH: &str = "/";

pub fn build(app: &AppHandle) -> tauri::Result<Menu<Wry>> {
    let item = |id: &str, label: &str, accelerator: &str| {
        MenuItemBuilder::with_id(format!("{PREFIX}{id}"), label)
            .accelerator(accelerator)
            .build(app)
    };
    let plain = |id: &str, label: &str| MenuItemBuilder::with_id(format!("{PREFIX}{id}"), label).build(app);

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
        .item(&item("new-lane", "New lane…", "CmdOrCtrl+N")?)
        .item(&item("add-repository", "Add repository…", "CmdOrCtrl+Shift+O")?)
        .item(&item("scan-folder", "Scan a folder…", "CmdOrCtrl+Shift+F")?)
        .item(&item("import-sessions", "Import sessions…", "CmdOrCtrl+Shift+I")?)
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
        .item(&plain("home", "Home")?)
        .item(&plain("tasks", "Tasks")?)
        .item(&plain("repositories", "Repositories")?)
        .item(&plain("limits", "Limits")?)
        .separator()
        .item(&item("command-menu", "Command launcher", "CmdOrCtrl+K")?)
        .item(&item("shortcuts", "Keyboard shortcuts", "CmdOrCtrl+/")?)
        .item(&item("toggle-theme", "Switch light and dark", "CmdOrCtrl+Shift+T")?)
        .item(&item("toggle-sidebar", "Toggle main sidebar", "CmdOrCtrl+Alt+S")?)
        .item(&item("toggle-pane", "Toggle page sidebar", "CmdOrCtrl+Alt+B")?)
        .separator()
        .item(&PredefinedMenuItem::fullscreen(app, None)?)
        .build()?;

    let agent_menu = SubmenuBuilder::new(app, "Agent")
        .item(&item("send-prompt", "Send message", "CmdOrCtrl+Enter")?)
        .item(&item("stop-agent", "Stop agent", "CmdOrCtrl+.")?)
        .item(&item("pick-model", "Choose agent and model…", "CmdOrCtrl+Shift+L")?)
        .build()?;

    let lane_menu = SubmenuBuilder::new(app, "Lane")
        .item(&item("toggle-lane-view", "Switch chat and diff", "CmdOrCtrl+Shift+D")?)
        .separator()
        .item(&item("commit-lane", "Commit…", "CmdOrCtrl+Shift+C")?)
        .item(&item("push-lane", "Push", "CmdOrCtrl+Shift+P")?)
        .item(&item("ship-lane", "Merge or create pull request…", "CmdOrCtrl+Shift+M")?)
        .item(&item("ship-options", "More merge options", "CmdOrCtrl+Shift+G")?)
        .separator()
        .item(&item("open-lane-in-editor", "Open in editor", "CmdOrCtrl+Shift+E")?)
        .item(&item("lane-actions", "More lane actions", "CmdOrCtrl+Shift+A")?)
        .build()?;

    let window_menu = SubmenuBuilder::new(app, "Window")
        .item(&PredefinedMenuItem::minimize(app, None)?)
        .item(&PredefinedMenuItem::maximize(app, Some("Zoom"))?)
        .build()?;

    Menu::with_items(app, &[&app_menu, &file_menu, &edit_menu, &view_menu, &agent_menu, &lane_menu, &window_menu])
}

pub fn keep_slash_key() {
    let main_menu = MainThreadMarker::new().and_then(|marker| NSApplication::sharedApplication(marker).mainMenu());
    if let Some(menu) = main_menu {
        keep_slash_key_in(&menu);
    }
}

fn keep_slash_key_in(menu: &NSMenu) {
    for item in (0..menu.numberOfItems()).filter_map(|index| menu.itemAtIndex(index)) {
        if item.keyEquivalent().to_string() == SLASH {
            item.setAllowsAutomaticKeyEquivalentLocalization(false);
        }
        if let Some(submenu) = item.submenu() {
            keep_slash_key_in(&submenu);
        }
    }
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
    use objc2::MainThreadMarker;
    use objc2_app_kit::{NSMenu, NSMenuItem};
    use objc2_foundation::NSString;

    use super::{command_of, keep_slash_key_in};

    fn append_item(menu: &NSMenu, marker: MainThreadMarker, key: &str) {
        let item = NSMenuItem::new(marker);
        item.setKeyEquivalent(&NSString::from_str(key));
        menu.addItem(&item);
    }

    #[test]
    fn keep_slash_key_should_stop_layout_remapping_of_only_the_slash_item_in_a_submenu() {
        let marker = unsafe { MainThreadMarker::new_unchecked() };
        let menu = NSMenu::new(marker);
        let submenu = NSMenu::new(marker);
        append_item(&submenu, marker, "/");
        append_item(&submenu, marker, "k");
        let holder = NSMenuItem::new(marker);
        holder.setSubmenu(Some(&submenu));
        menu.addItem(&holder);

        keep_slash_key_in(&menu);

        let remapped = |index| submenu.itemAtIndex(index).unwrap().allowsAutomaticKeyEquivalentLocalization();
        assert!(!remapped(0));
        assert!(remapped(1));
    }

    #[test]
    fn command_of_should_strip_prefix_when_item_belongs_to_app_menu() {
        assert_eq!(command_of("menu.new-lane"), Some("new-lane"));
    }

    #[test]
    fn command_of_should_return_none_when_item_belongs_to_tray() {
        assert_eq!(command_of("quit"), None);
    }
}
