using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks;

internal static class TaskLimits
{
    public const int MaximumTitleLength = 500;
    public const int MaximumDescriptionLength = 200_000;
    public const int MaximumLabels = 50;
    public const int MaximumLabelNameLength = 64;
    public const int MaximumColorLength = 32;
    public const int DefaultPageSize = 50;
    public const int MaximumPageSize = 200;
    public const int MaximumLaneTasks = 20;

    public static void Title(string? title, ref ValidationErrors errors, string field = "Title")
    {
        if (errors.Require(ValidationRules.NotEmpty(title), field, ValidationTexts.Required("Title cannot be empty.")))
        {
            errors.Require(ValidationRules.MaximumLength(title, MaximumTitleLength), field, ValidationTexts.LengthOutOfRange("Title", 1, MaximumTitleLength));
        }
    }

    public static void Description(string? description, ref ValidationErrors errors) =>
        errors.Require(ValidationRules.MaximumLength(description, MaximumDescriptionLength), "Description", ValidationTexts.LengthOutOfRange("Description", 0, MaximumDescriptionLength));

    public static void Labels(IReadOnlyList<string>? labels, ref ValidationErrors errors)
    {
        if (labels is null)
        {
            return;
        }

        errors.Require(labels.Count <= MaximumLabels, "Labels", ValidationTexts.OutOfRange("Labels", 0, MaximumLabels));
        foreach (var label in labels)
        {
            if (!errors.Require(ValidationRules.NotEmpty(label) && label.Trim().Length <= MaximumLabelNameLength, "Labels", ValidationTexts.LengthOutOfRange("Label", 1, MaximumLabelNameLength)))
            {
                return;
            }
        }
    }

    public static void Page(int take, ref ValidationErrors errors) =>
        errors.Require(ValidationRules.InRange(take, 1, MaximumPageSize), "Take", ValidationTexts.OutOfRange("Take", 1, MaximumPageSize));
}
