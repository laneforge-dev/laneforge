namespace Laneforge.Server.Sidecar;

internal sealed class SidecarOptions
{
    public const string Section = "Laneforge:Server:Sidecar";

    public bool ExitWhenStandardInputCloses { get; set; } = true;

    public string[] AllowedOrigins { get; set; } = ["tauri://localhost", "http://tauri.localhost", "http://localhost:1420"];
}
