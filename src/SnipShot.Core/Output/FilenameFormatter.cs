using System.Globalization;
using System.Text;

namespace SnipShot.Core.Output;

/// <summary>
/// Template syntax: plain text is literal; anything inside {braces} is a .NET custom date/time format.
/// Example: "Screenshot {yyyy-MM-dd HH.mm.ss}" -> "Screenshot 2026-12-27 14.05.09".
/// (Braces are needed because letters such as s, m, d in plain text would otherwise be read as date codes.)
/// </summary>
public static class FilenameFormatter
{
    public const string DefaultTemplate = "Screenshot {yyyy-MM-dd HH.mm.ss}";
    public const string FallbackName = "Screenshot";
    private const int MaxLength = 120;

    // Windows rules, applied on every OS so behaviour (and tests) are identical.
    private const string InvalidChars = "<>:\"/\\|?*";

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    public static string Format(string? template, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(template)) template = DefaultTemplate;

        var sb = new StringBuilder();
        int i = 0;
        while (i < template.Length)
        {
            char c = template[i];
            if (c == '{')
            {
                int close = template.IndexOf('}', i + 1);
                if (close > i + 1)
                {
                    string format = template.Substring(i + 1, close - i - 1);
                    try
                    {
                        sb.Append(now.ToString(format, CultureInfo.InvariantCulture));
                        i = close + 1;
                        continue;
                    }
                    catch (FormatException)
                    {
                        // fall through: treat the brace as literal text
                    }
                }
            }
            sb.Append(c);
            i++;
        }
        return Sanitize(sb.ToString());
    }

    /// <summary>Makes a string safe to use as a Windows file name (without directory).</summary>
    public static string Sanitize(string name)
    {
        var sb = new StringBuilder(name.Length);
        foreach (char c in name)
            sb.Append(c < 32 || InvalidChars.Contains(c) ? '_' : c);

        string result = sb.ToString().Trim().TrimEnd('.', ' ');

        if (result.Length > MaxLength)
            result = result.Substring(0, MaxLength).TrimEnd('.', ' ');

        if (result.Length == 0) return FallbackName;

        int dot = result.IndexOf('.');
        string stem = dot >= 0 ? result.Substring(0, dot) : result;
        if (ReservedNames.Contains(stem)) result = "_" + result;

        return result;
    }

    /// <summary>First free path: "name.png", then "name (2).png", "name (3).png", ... <paramref name="extension"/> includes the dot.</summary>
    public static string GetUniquePath(string folder, string baseName, string extension, Func<string, bool> exists)
    {
        string candidate = Path.Combine(folder, baseName + extension);
        if (!exists(candidate)) return candidate;

        for (int n = 2; n < 10_000; n++)
        {
            candidate = Path.Combine(folder, $"{baseName} ({n}){extension}");
            if (!exists(candidate)) return candidate;
        }
        throw new IOException("Could not find a free file name.");
    }
}
