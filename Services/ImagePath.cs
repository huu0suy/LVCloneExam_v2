namespace LVCloneExam.Services;

public static class ImagePath
{
    /// <summary>
    /// If the value is a plain filename -> assume under /assets/lv/.
    /// If the value contains a slash -> treat it as a relative web path under wwwroot.
    /// </summary>
    public static string Resolve(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "/assets/lv/placeholder.png";

        var v = value.Trim();

        // Normalize old patterns
        if (v.StartsWith("../"))
            v = v[3..];

        if (v.StartsWith("~/"))
            v = v[2..];

        if (v.Contains("/"))
        {
            if (!v.StartsWith("/")) v = "/" + v;
            return v;
        }

        return "/assets/lv/" + v;
    }
}
