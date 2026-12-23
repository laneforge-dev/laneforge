using Laneforge.Agents.Claude.Installation;

namespace Laneforge.Agents.UnitTests.Claude;

public sealed class ClaudePlansTests
{
    [Theory]
    [InlineData("max", "max_5x", "max_5x")]
    [InlineData("max", "max_20x", "max_20x")]
    [InlineData("max", null, "max")]
    [InlineData("max", "default_claude_max", "max")]
    [InlineData("pro", null, "pro")]
    [InlineData("team", null, "team")]
    [InlineData("enterprise", null, "enterprise")]
    [InlineData("ultra", null, null)]
    [InlineData(null, null, null)]
    public void A_subscription_login_maps_its_tier_and_type(string? subscriptionType, string? planTier, string? expected)
    {
        var status = ClaudeAuthReader.Parse(Status(true, "claude.ai", "firstParty", subscriptionType, planTier));

        status!.Plan.Should().Be(expected);
    }

    [Theory]
    [InlineData("api_key", "firstParty")]
    [InlineData("console", "firstParty")]
    [InlineData("claude.ai", "bedrock")]
    [InlineData("claude.ai", "vertex")]
    public void A_login_that_is_not_a_first_party_subscription_is_an_api_key(string authMethod, string apiProvider)
    {
        var status = ClaudeAuthReader.Parse(Status(true, authMethod, apiProvider, "max", "max_5x"));

        status!.Plan.Should().Be("api_key");
    }

    [Fact]
    public void A_signed_out_login_has_no_plan()
    {
        var status = ClaudeAuthReader.Parse(Status(false, "claude.ai", "firstParty", "max", "max_5x"));

        status!.Plan.Should().BeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("Not JSON")]
    [InlineData("""{"loggedIn":""")]
    [InlineData("[]")]
    public void Malformed_output_has_no_status(string output) =>
        ClaudeAuthReader.Parse(output).Should().BeNull();

    [Fact]
    public void Output_without_plan_fields_has_no_plan()
    {
        var status = ClaudeAuthReader.Parse("""{"loggedIn":true,"authMethod":"claude.ai","email":"redacted@example.invalid"}""");

        status!.Plan.Should().BeNull();
    }

    private static string Status(bool loggedIn, string authMethod, string apiProvider, string? subscriptionType, string? planTier) =>
        $$"""
          {
            "loggedIn": {{(loggedIn ? "true" : "false")}},
            "authMethod": "{{authMethod}}",
            "apiProvider": "{{apiProvider}}",
            "email": "redacted@example.invalid",
            "orgId": "00000000-0000-0000-0000-000000000000",
            "orgName": "Example Org",
            "subscriptionType": {{Json(subscriptionType)}},
            "planTier": {{Json(planTier)}},
            "loginExpiresAt": "2030-01-01T00:00:00Z"
          }
          """;

    private static string Json(string? value) => value is null ? "null" : $"\"{value}\"";
}
