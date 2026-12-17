using Laneforge.Common.Texts;

namespace Laneforge.Testing.Texts;

public static class TestText
{
    public static DisplayText Of(string text) => DisplayText.Plain("Test.Text", text);
}
