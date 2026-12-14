using System.Text.Json;
using Laneforge.Agents.Codex.Hooks;
using Laneforge.Agents.Codex.Parsing;

namespace Laneforge.Agents.UnitTests.Codex;

public sealed class CodexPluginHooksTests
{
    private const string Listed = """
        {"data":[{"cwd":"/home","hooks":[
          {"key":"laneforge@laneforge:stop:0","pluginId":"laneforge@laneforge","currentHash":"h1","trustStatus":"untrusted"},
          {"key":"laneforge@laneforge:session-start:0","pluginId":"laneforge@laneforge","currentHash":"h2","trustStatus":"trusted"},
          {"key":"other@x:stop:0","pluginId":"other@x","currentHash":"h3","trustStatus":"untrusted"}]}]}
        """;

    [Fact]
    public void Only_laneforge_hooks_are_read()
    {
        var hooks = CodexPluginHooks.ReadLaneforgeHooks(JsonSerializer.Deserialize(Listed, CodexJsonContext.Default.HooksListResult));

        hooks.Select(hook => hook.Key).Should().Equal("laneforge@laneforge:stop:0", "laneforge@laneforge:session-start:0");
        hooks[0].NeedsTrust.Should().BeTrue();
        hooks[1].NeedsTrust.Should().BeFalse();
    }

    [Fact]
    public void Trust_edit_upserts_only_untrusted_hooks()
    {
        var hooks = CodexPluginHooks.ReadLaneforgeHooks(JsonSerializer.Deserialize(Listed, CodexJsonContext.Default.HooksListResult));

        var edits = CodexPluginHooks.TrustEdits(hooks);

        var json = JsonSerializer.Serialize(new Laneforge.Agents.Codex.Protocol.Daemon.ConfigBatchWriteParams(edits, true), CodexJsonContext.Default.ConfigBatchWriteParams);
        json.Should().Be("""{"edits":[{"keyPath":"hooks.state","value":{"laneforge@laneforge:stop:0":{"trusted_hash":"h1"}},"mergeStrategy":"upsert"}],"reloadUserConfig":true}""");
    }

    [Fact]
    public void Untrust_edits_replace_every_hook_with_null()
    {
        var edits = CodexPluginHooks.UntrustEdits([new CodexPluginHook("a\"b", "h", "trusted")]);

        var json = JsonSerializer.Serialize(new Laneforge.Agents.Codex.Protocol.Daemon.ConfigBatchWriteParams(edits, true), CodexJsonContext.Default.ConfigBatchWriteParams);
        json.Should().Be("""{"edits":[{"keyPath":"hooks.state.\u0022a\\\u0022b\u0022","value":null,"mergeStrategy":"replace"}],"reloadUserConfig":true}""");
    }
}
