namespace Laneforge.Cli.IntegrationTests.Support;

internal sealed record StubRequest(string Path, string Body, string Method = "POST", string Query = "");
