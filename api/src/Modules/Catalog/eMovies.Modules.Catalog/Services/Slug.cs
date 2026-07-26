using System.Text;
using System.Text.RegularExpressions;

namespace eMovies.Modules.Catalog.Services;

/// <summary>Turns a display title into a stable URL key.</summary>
internal static partial class Slug
{
    public static string From(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var ch in normalized)
        {
            // Drop diacritics: "Amélie" becomes "amelie".
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch)
                != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                builder.Append(ch);
            }
        }

        var slug = NonSlugCharacters().Replace(builder.ToString().ToLowerInvariant(), "-");
        return slug.Trim('-');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugCharacters();
}
