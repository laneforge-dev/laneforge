using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Labels;

internal static class TaskLabelRules
{
    public static void Name(string? name, ref ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(name), "Name", ValidationTexts.Required("Name cannot be empty.")))
        {
            errors.Require(name!.Trim().Length <= TaskLimits.MaximumLabelNameLength, "Name", ValidationTexts.LengthOutOfRange("Name", 1, TaskLimits.MaximumLabelNameLength));
        }
    }

    public static void Color(string? color, ref ValidationErrors errors)
    {
        if (errors.Require(ValidationRules.NotEmpty(color), "Color", ValidationTexts.Required("Color cannot be empty.")))
        {
            errors.Require(color!.Trim().Length <= TaskLimits.MaximumColorLength, "Color", ValidationTexts.LengthOutOfRange("Color", 1, TaskLimits.MaximumColorLength));
        }
    }
}
