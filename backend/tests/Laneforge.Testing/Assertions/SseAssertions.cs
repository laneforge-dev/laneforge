using AwesomeAssertions.Execution;
using Laneforge.Testing.Hosting;

namespace Laneforge.Testing.Assertions;

public sealed class SseAssertions(SseReader subject, AssertionChain chain)
{
    public async Task<SseMessage> ReceiveEventAsync(string type, TimeSpan within, string because = "", params object[] becauseArgs)
    {
        using var timeout = new CancellationTokenSource(within);
        try
        {
            while (await subject.ReadAsync(timeout.Token) is { } message)
            {
                if (message.Event == type)
                {
                    return message;
                }
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
        }

        chain.BecauseOf(because, becauseArgs)
            .FailWith("Expected event {0} within {1}{reason}, but it did not arrive.", type, within);
        throw new InvalidOperationException("Unreachable.");
    }
}
