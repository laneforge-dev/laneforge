namespace Laneforge.Testing.Files;

public static class Golden
{
    public static string Path(string relativePath) =>
        System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", relativePath);

    public static byte[] Bytes(string relativePath) => File.ReadAllBytes(Path(relativePath));

    public static string Text(string relativePath) => File.ReadAllText(Path(relativePath));
}
