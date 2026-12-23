using System.Globalization;
using System.Text;

namespace Laneforge.App.Workspaces.Lanes;

internal static class LaneBranchNames
{
    public const int MaxSlugLength = 48;
    public const string FallbackSlug = "lane";

    private const int MaxSuffixAttempts = 1000;

    public static string Slug(string? text, int maxLength = MaxSlugLength)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var decomposed = text.Normalize(NormalizationForm.FormD);
        var slug = new StringBuilder(Math.Min(decomposed.Length, maxLength + 1));
        var pendingDash = false;
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lower = char.ToLowerInvariant(character);
            var letters = char.IsAsciiLetterLower(lower) || char.IsAsciiDigit(lower) ? null : Transliterate(lower);
            if (letters is not null || char.IsAsciiLetterLower(lower) || char.IsAsciiDigit(lower))
            {
                if (pendingDash && slug.Length > 0)
                {
                    slug.Append('-');
                }

                if (letters is null)
                {
                    slug.Append(lower);
                }
                else
                {
                    slug.Append(letters);
                }

                pendingDash = false;
            }
            else
            {
                pendingDash = true;
            }
        }

        return Truncate(slug.ToString(), maxLength);
    }

    public static string Unique(string prefix, string slug, IReadOnlySet<string> taken)
    {
        var root = slug.Length == 0 ? FallbackSlug : slug;
        var candidate = prefix + root;
        if (!taken.Contains(candidate))
        {
            return candidate;
        }

        for (var attempt = 2; attempt < MaxSuffixAttempts; attempt++)
        {
            var suffix = string.Create(CultureInfo.InvariantCulture, $"-{attempt}");
            candidate = prefix + Truncate(root, MaxSlugLength - suffix.Length) + suffix;
            if (!taken.Contains(candidate))
            {
                return candidate;
            }
        }

        return prefix + root + "-" + Guid.NewGuid().ToString("N")[..8];
    }

    public static string FolderOf(string branch, string prefix)
    {
        var tail = branch.StartsWith(prefix, StringComparison.Ordinal) && branch.Length > prefix.Length ? branch[prefix.Length..] : branch;
        var folder = Slug(tail, BranchNameRules.MaxLength);
        return folder.Length == 0 ? FallbackSlug : folder;
    }

    public static string ForTask(string key, string title)
    {
        var keySlug = Slug(key);
        var titleSlug = Slug(title, Math.Max(0, MaxSlugLength - keySlug.Length - 1));
        return titleSlug.Length == 0 ? keySlug : keySlug.Length == 0 ? titleSlug : $"{keySlug}-{titleSlug}";
    }

    private static string? Transliterate(char character) => character switch
    {
        'ß' => "ss",
        'æ' => "ae",
        'œ' => "oe",
        'ø' => "o",
        'ł' => "l",
        'đ' => "d",
        'ð' => "d",
        'þ' => "th",
        'ı' => "i",
        _ => null
    };

    private static string Truncate(string slug, int maxLength)
    {
        if (slug.Length <= maxLength)
        {
            return slug;
        }

        var cut = slug[..maxLength];
        var lastDash = cut.LastIndexOf('-');
        if (lastDash > maxLength / 2)
        {
            cut = cut[..lastDash];
        }

        return cut.Trim('-');
    }
}
