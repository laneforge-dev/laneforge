use std::path::PathBuf;

fn main() {
    copy_sqlite_for_dev();
    tauri_build::build();
}

fn copy_sqlite_for_dev() {
    println!("cargo:rerun-if-changed=binaries/libe_sqlite3.dylib");
    let source = PathBuf::from("binaries/libe_sqlite3.dylib");
    let Some(profile_dir) = std::env::var_os("OUT_DIR")
        .map(PathBuf::from)
        .and_then(|out| out.ancestors().nth(3).map(PathBuf::from))
    else {
        return;
    };
    if source.exists() {
        let _ = std::fs::copy(&source, profile_dir.join("libe_sqlite3.dylib"));
    }
}
