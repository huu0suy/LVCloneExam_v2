using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LVCloneExam.Services;

public static class SlugHelper
{
    public static string Slugify(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";

        // Lower
        var lower = text.Trim().ToLowerInvariant();

        // Remove diacritics
        var normalized = lower.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var ch in normalized)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (uc != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        var noDiacritics = sb.ToString().Normalize(NormalizationForm.FormC);

        // Replace đ/Đ
        noDiacritics = noDiacritics.Replace("đ", "d").Replace("Đ", "d");

        // Keep alphanum + spaces + dashes
        var cleaned = Regex.Replace(noDiacritics, @"[^a-z0-9\s-]", "");
        cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();

        // Spaces to dash
        var dashed = cleaned.Replace(" ", "-");
        dashed = Regex.Replace(dashed, @"-+", "-");

        return dashed;
    }
}
