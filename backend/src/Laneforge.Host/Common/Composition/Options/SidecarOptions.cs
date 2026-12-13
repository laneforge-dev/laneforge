using System.ComponentModel.DataAnnotations;

#pragma warning disable IL2026

namespace Laneforge.Host.Common.Composition.Options;

internal sealed class SidecarOptions
{
    public const string Section = nameof(SidecarOptions);

    public bool ExitWhenStandardInputCloses { get; set; } = true;

    [Required]
    [MinLength(1)]
    public string[] AllowedOrigins { get; set; } = ["tauri://localhost", "http://tauri.localhost", "http://localhost:1420"];
}

#pragma warning restore IL2026
