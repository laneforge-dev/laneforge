using System.Net;

namespace Laneforge.Server.IntegrationTests.Workspaces;

internal sealed record RouteExpectation(HttpMethod Method, string Path, HttpContent? Body, HttpStatusCode Status);
