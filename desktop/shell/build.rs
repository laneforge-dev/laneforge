use std::path::PathBuf;

fn main() {
    copy_sqlite_for_dev();
    tauri_build::build();
}

const SQLITE_LIBRARIES: [&str; 2] = ["libe_sqlite3.dylib", "e_sqlite3.dll"];

fn copy_sqlite_for_dev() {
    let Some(profile_dir) = std::env::var_os("OUT_DIR")
        .map(PathBuf::from)
        .and_then(|out| out.ancestors().nth(3).map(PathBuf::from))
    else {
        return;
    };
    for library in SQLITE_LIBRARIES {
        println!("cargo:rerun-if-changed=binaries/{library}");
        let source = PathBuf::from("binaries").join(library);
        if source.exists() {
            let _ = std::fs::copy(&source, profile_dir.join(library));
        }
    }
}
