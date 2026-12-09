using Laneforge.Core.Media.Models;
using Laneforge.Host.Features.Share.Exceptions;
using Microsoft.AspNetCore.StaticFiles;

namespace Laneforge.Host.Features.Share.Services;

internal static class SharedFileReader
{
    private const string UnknownMediaType = "application/octet-stream";
    private const int SignatureLength = 12;

    private static readonly FileExtensionContentTypeProvider MediaTypes = new();

    public static async Task<MediaCapture> ReadAsync(
        string path,
        string? caption,
        IReadOnlyList<string?> baseDirectories,
        CancellationToken cancellationToken)
    {
        var fullPath = Resolve(path.Trim(), baseDirectories);
        if (Directory.Exists(fullPath))
        {
            throw new SharedFileNotRegularException(fullPath);
        }

        if (!File.Exists(fullPath))
        {
            throw new SharedFileNotFoundException($"No file exists at '{fullPath}'.");
        }

        var name = Path.GetFileName(fullPath);
        try
        {
            return await DetectImageAsync(fullPath, cancellationToken) is { } imageType
                ? new MediaCapture(MediaKind.Image, MediaSources.Sent, name, imageType, await File.ReadAllBytesAsync(fullPath, cancellationToken), Caption: caption)
                : new MediaCapture(MediaKind.File, MediaSources.Sent, name, MediaTypeOf(name), Path: fullPath, Caption: caption);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SharedFileNotFoundException($"'{fullPath}' could not be read: {exception.Message}");
        }
    }

    private static string Resolve(string path, IReadOnlyList<string?> baseDirectories)
    {
        if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal))
        {
            path = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[1..].TrimStart('/', '\\'));
        }

        if (Path.IsPathFullyQualified(path))
        {
            return Path.GetFullPath(path);
        }

        return baseDirectories.FirstOrDefault(directory => directory is { Length: > 0 } && Path.IsPathFullyQualified(directory)) is { } baseDirectory
            ? Path.GetFullPath(path, baseDirectory)
            : throw new SharedFileNotFoundException($"'{path}' is relative and the session folder is unknown. Pass an absolute path.");
    }

    private static string MediaTypeOf(string name) =>
        MediaTypes.TryGetContentType(name, out var mediaType) ? mediaType : UnknownMediaType;

    private static async Task<string?> DetectImageAsync(string path, CancellationToken cancellationToken)
    {
        var header = new byte[SignatureLength];
        await using var stream = File.OpenRead(path);
        var length = await stream.ReadAtLeastAsync(header, SignatureLength, false, cancellationToken);
        var bytes = header.AsSpan(0, length);
        return bytes switch
        {
            [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "image/png",
            [0xFF, 0xD8, 0xFF, ..] => "image/jpeg",
            [0x47, 0x49, 0x46, 0x38, 0x37 or 0x39, 0x61, ..] => "image/gif",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50] => "image/webp",
            _ => null
        };
    }
}
