use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::mpsc::{channel, Receiver};
use std::sync::Mutex;
use std::time::Duration;

use serde::Serialize;
use tauri::{AppHandle, Emitter, Manager};
use tauri_plugin_notification::NotificationExt;
use tauri_plugin_shell::process::{CommandChild, CommandEvent};
use tauri_plugin_shell::ShellExt;

use crate::{handshake, token};

const SIDECAR_NAME: &str = "laneforge-host";
const TOKEN_VARIABLE: &str = "LANEFORGE_TOKEN";
#[cfg(debug_assertions)]
const EXTERNAL_PORT_VARIABLE: &str = "LANEFORGE_DEV_HOST_PORT";
const STOP_TIMEOUT: Duration = Duration::from_secs(8);

#[derive(Clone, Serialize)]
pub struct HostConnection {
    pub port: u16,
    pub token: String,
}

#[derive(Default)]
pub struct HostState {
    connection: Mutex<Option<HostConnection>>,
    child: Mutex<Option<CommandChild>>,
    terminated: Mutex<Option<Receiver<()>>>,
    stopping: AtomicBool,
}

impl HostState {
    pub fn connection(&self) -> Option<HostConnection> {
        self.connection.lock().unwrap().clone()
    }
}

pub fn start(app: &AppHandle) -> Result<(), Box<dyn std::error::Error>> {
    #[cfg(debug_assertions)]
    if let Some(external) = external_connection() {
        let state = app.state::<HostState>();
        state.connection.lock().unwrap().replace(external.clone());
        eprintln!("[{SIDECAR_NAME}] using external host on port {}", external.port);
        let _ = app.emit("host-ready", external);
        return Ok(());
    }

    let token = token::generate();
    let (mut events, child) = app
        .shell()
        .sidecar(SIDECAR_NAME)?
        .env(TOKEN_VARIABLE, &token)
        .spawn()?;

    let (terminated_sender, terminated_receiver) = channel();
    let state = app.state::<HostState>();
    state.child.lock().unwrap().replace(child);
    state.terminated.lock().unwrap().replace(terminated_receiver);

    let app = app.clone();
    tauri::async_runtime::spawn(async move {
        while let Some(event) = events.recv().await {
            match event {
                CommandEvent::Stdout(line) => on_stdout(&app, &token, &line),
                CommandEvent::Stderr(line) => {
                    eprintln!("[{SIDECAR_NAME}] {}", String::from_utf8_lossy(&line).trim_end());
                }
                CommandEvent::Error(message) => eprintln!("[{SIDECAR_NAME}] {message}"),
                CommandEvent::Terminated(payload) => {
                    on_terminated(&app, payload.code);
                    let _ = terminated_sender.send(());
                }
                _ => {}
            }
        }
    });

    Ok(())
}

pub fn stop(app: &AppHandle) {
    let state = app.state::<HostState>();
    state.stopping.store(true, Ordering::SeqCst);
    let child = state.child.lock().unwrap().take();
    let pid = child.as_ref().map(CommandChild::pid);
    drop(child);

    let terminated = state.terminated.lock().unwrap().take();
    if let (Some(terminated), Some(pid)) = (terminated, pid) {
        if terminated.recv_timeout(STOP_TIMEOUT).is_err() {
            eprintln!("[{SIDECAR_NAME}] did not exit within {STOP_TIMEOUT:?}, killing process {pid}");
            force_kill(pid);
        }
    }
}

#[cfg(not(windows))]
fn force_kill(pid: u32) {
    let _ = std::process::Command::new("/bin/kill").arg("-9").arg(pid.to_string()).status();
}

#[cfg(windows)]
fn force_kill(pid: u32) {
    use std::os::windows::process::CommandExt;

    const CREATE_NO_WINDOW: u32 = 0x0800_0000;
    let _ = std::process::Command::new("taskkill")
        .args(["/F", "/PID", &pid.to_string()])
        .creation_flags(CREATE_NO_WINDOW)
        .status();
}

#[cfg(debug_assertions)]
fn external_connection() -> Option<HostConnection> {
    let port = std::env::var(EXTERNAL_PORT_VARIABLE).ok()?.parse().ok()?;
    let token = std::env::var(TOKEN_VARIABLE).ok()?;
    Some(HostConnection { port, token })
}

fn on_stdout(app: &AppHandle, token: &str, line: &[u8]) {
    let state = app.state::<HostState>();
    let mut connection = state.connection.lock().unwrap();
    if connection.is_some() {
        return;
    }

    if let Some(port) = handshake::parse_port(line) {
        let ready = HostConnection { port, token: token.to_owned() };
        connection.replace(ready.clone());
        eprintln!("[{SIDECAR_NAME}] ready on port {port}");
        let _ = app.emit("host-ready", ready);
    }
}

fn on_terminated(app: &AppHandle, code: Option<i32>) {
    let state = app.state::<HostState>();
    state.connection.lock().unwrap().take();
    if state.stopping.load(Ordering::SeqCst) {
        return;
    }

    eprintln!("[{SIDECAR_NAME}] exited unexpectedly with code {code:?}");
    let _ = app.emit("host-exited", code);
    let _ = app
        .notification()
        .builder()
        .title("Laneforge stopped working")
        .body("The local Laneforge host exited. Restart the app to continue.")
        .show();
}

#[cfg(test)]
mod tests {
    use std::process::{Child, Command};
    use std::time::{Duration, Instant};

    use super::force_kill;

    fn long_running() -> Child {
        if cfg!(windows) {
            Command::new("ping").args(["-n", "60", "127.0.0.1"]).spawn().unwrap()
        } else {
            Command::new("sleep").arg("60").spawn().unwrap()
        }
    }

    #[test]
    fn force_kill_should_end_process_when_it_is_still_running() {
        let mut child = long_running();

        force_kill(child.id());

        let deadline = Instant::now() + Duration::from_secs(5);
        while child.try_wait().unwrap().is_none() {
            assert!(Instant::now() < deadline, "process {} is still running", child.id());
            std::thread::sleep(Duration::from_millis(50));
        }
    }
}
