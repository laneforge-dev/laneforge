using System.Buffers;
using System.Text;
using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Claude.Hooks;
using Laneforge.Agents.Models.Hooks;

namespace Laneforge.Benchmarks.Agents;

public class HookParseFormatBenchmarks : BenchmarkBase
{
    private readonly ClaudeHooks _hooks = new(null!, null!);
    private readonly ArrayBufferWriter<byte> _output = new(4096);
    private readonly byte[] _permission = Encoding.UTF8.GetBytes("""{"session_id":"s1","cwd":"/repo","hook_event_name":"PermissionRequest","tool_name":"Bash","tool_use_id":"toolu_1","tool_input":{"command":"rm -rf build","description":"Clean"},"permission_suggestions":[{"type":"addRules","rules":[{"toolName":"Bash","ruleContent":"rm -rf build"}],"behavior":"allow","destination":"localSettings"}]}""");
    private readonly byte[] _activity = Encoding.UTF8.GetBytes("""{"session_id":"s1","cwd":"/repo","hook_event_name":"PostToolUse","tool_name":"Bash","tool_use_id":"toolu_1","tool_input":{"command":"ls"},"tool_response":{"stdout":"a\nb","stderr":""}}""");

    [Benchmark]
    public int PermissionParseAndFormat()
    {
        var request = _hooks.Parse(AgentHookKind.PermissionRequest, _permission);
        _output.ResetWrittenCount();
        _hooks.Format(request, AllowToolHookResult.Instance, _output);
        return _output.WrittenCount;
    }

    [Benchmark]
    public AgentHookRequest ActivityParse() => _hooks.Parse(AgentHookKind.Activity, _activity);
}
