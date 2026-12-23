using System.Globalization;

namespace Laneforge.App.Mediator;

internal static class ValidationTexts
{
    private const string Minimum = "minimum";
    private const string Maximum = "maximum";
    private const string Allowed = "allowed";
    private const string Other = "other";

    public static readonly DisplayText PathRequired = Required("This field is required.");
    public static readonly DisplayText BaseBranchRequired = Required("This field is required.");
    public static readonly DisplayText PathNotAbsolute = DisplayText.Plain(TextCodes.ValidationPathNotAbsolute, "Path must be an absolute path.");
    public static readonly DisplayText PathNotRelative = DisplayText.Plain(TextCodes.ValidationPathNotRelative, "Path must be relative to the repository and stay inside it.");
    public static readonly DisplayText CommitInvalid = DisplayText.Plain(TextCodes.ValidationCommitInvalid, "Enter a full commit hash (40 or 64 characters).");
    public static readonly DisplayText LaneNameInvalid = DisplayText.Plain(
        TextCodes.ValidationLaneNameInvalid,
        "Lane names use 1 to 80 characters on one line and cannot be 'main'.");
    public static readonly DisplayText PromptEmpty = DisplayText.Plain(TextCodes.ValidationPromptEmpty, "Write a message or attach a file.");
    public static readonly DisplayText NoFileSelected = DisplayText.Plain(TextCodes.ValidationSelectionEmpty, "Select at least one item.");
    public static readonly DisplayText NoSessionSelected = DisplayText.Plain(TextCodes.ValidationSelectionEmpty, "Select at least one item.");
    public static readonly DisplayText NoIssueSelected = DisplayText.Plain(TextCodes.ValidationSelectionEmpty, "Select at least one item.");
    public static readonly DisplayText SessionIncomplete = DisplayText.Plain(TextCodes.ValidationSessionIncomplete, "Every session needs an agent id and an external session id.");
    public static readonly DisplayText InvalidCursor = DisplayText.Plain(TextCodes.ValidationInvalidCursor, "The cursor must be one returned by a previous page.");
    public static readonly DisplayText InvalidAfterCursor = DisplayText.Plain(TextCodes.ValidationInvalidCursor, "The cursor must be one returned by a previous page.");
    public static readonly DisplayText TaskPrefixInvalid = DisplayText.Plain(TextCodes.ValidationTaskPrefixInvalid, "Task prefixes use 2 to 6 uppercase letters or digits.");
    public static readonly DisplayText BranchNameInvalid = DisplayText.Plain(TextCodes.ValidationBranchNameInvalid, "Use a valid Git branch name: no spaces, no ~ ^ : ? * [ or \\, no .., and no leading or trailing slash or dot.");
    public static readonly DisplayText BranchTaken = DisplayText.Plain(TextCodes.ValidationBranchTaken, "A branch with this name already exists.");
    public static readonly DisplayText InvalidOrder = DisplayText.Plain(TextCodes.ValidationInvalidOrder, "The start must be before the end.");

    public static DisplayText Required(string text) => DisplayText.Plain(TextCodes.ValidationRequired, text);

    public static DisplayText OutOfRange(string name, double minimum, double maximum, string unit = "") =>
        new(
            TextCodes.ValidationOutOfRange,
            string.Create(CultureInfo.InvariantCulture, $"{name} must be between {minimum} and {maximum}{unit}."),
            new ErrorValues { { Minimum, minimum }, { Maximum, maximum } });

    public static DisplayText LengthOutOfRange(string name, int minimum, int maximum) =>
        new(
            TextCodes.ValidationLengthOutOfRange,
            string.Create(CultureInfo.InvariantCulture, $"{name} must contain {minimum} to {maximum} characters."),
            new ErrorValues { { Minimum, minimum }, { Maximum, maximum } });

    public static DisplayText NotAllowed(string name, params IEnumerable<string> allowed)
    {
        var list = string.Join(", ", allowed);
        return new DisplayText(TextCodes.ValidationNotAllowed, $"{name} must be one of: {list}.", new ErrorValues { { Allowed, list } });
    }

    public static DisplayText NotAllowed<TEnum>(string name)
        where TEnum : struct, Enum => NotAllowed(name, Enum.GetNames<TEnum>());

    public static DisplayText Unknown(string name, string? value) =>
        new(TextCodes.ValidationUnknown, value is null ? $"{name} is unknown." : $"{name} '{value}' is unknown.", new ErrorValues { { "value", value } });

    public static DisplayText Negative(string name) => DisplayText.Plain(TextCodes.ValidationNegative, $"{name} cannot be negative.");

    public static DisplayText Exclusive(string first, string second) =>
        new(TextCodes.ValidationExclusive, $"Use either {first} or {second}, not both.", new ErrorValues { { Other, first } });

    public static DisplayText PeriodTooLong(int days) =>
        new(TextCodes.ValidationPeriodTooLong, $"The period can be at most {days} days.", new ErrorValues { { Maximum, days } });

    public static DisplayText SelectionTooLarge(int sessions) =>
        new(TextCodes.ValidationSelectionTooLarge, $"Import at most {sessions} sessions at once.", new ErrorValues { { Maximum, sessions } });

    public static DisplayText FileNotFound(string agent) =>
        new(TextCodes.ValidationFileNotFound, $"{agent} path must be an absolute path to an existing file.", new ErrorValues { { "agent", agent } });
}
