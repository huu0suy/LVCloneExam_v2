using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LVCloneExam.Services;

/// <summary>
/// Small helper to make search more forgiving (case-insensitive, VN diacritics-insensitive).
/// Intended for demo/exam datasets.
/// </summary>
public static class SearchText
{
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";

        var s = input.Trim().ToLowerInvariant();

        // FormD splits base char + diacritics (e.g., "ố" -> "o" + mark)
        var formD = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);

        foreach (var ch in formD)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (uc == UnicodeCategory.NonSpacingMark) continue;

            // VN special case
            if (ch == 'đ') { sb.Append('d'); continue; }

            // Keep only letters + digits; convert everything else to space
            if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            else sb.Append(' ');
        }

        // Collapse multiple spaces
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }

    public static string[] Tokens(string? input)
    {
        var n = Normalize(input);
        if (string.IsNullOrWhiteSpace(n)) return Array.Empty<string>();
        return n.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public static bool ContainsAllTokens(string haystackNormalized, string[] tokens)
    {
        if (tokens.Length == 0) return true;
        foreach (var t in tokens)
        {
            if (!haystackNormalized.Contains(t)) return false;
        }
        return true;
    }
}
