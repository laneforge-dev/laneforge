namespace Laneforge.Host.Common.Composition.Options;

[Option]
internal sealed class SidecarOptions
{
    public bool ExitWhenStandardInputCloses { get; set; } = true;

    public string[] AllowedOrigins { get; set; } = ["tauri://localhost", "http://tauri.localhost", "http://localhost:1420"];
}
