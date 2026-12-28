using System.Globalization;
using System.Text.RegularExpressions;

namespace KameraControl.Core;

public record NewsPart(string Text, Uri? Link = null);
public record NewsLine(int Level, IReadOnlyList<NewsPart> Parts);

public record News(DateOnly Date, IReadOnlyList<NewsLine> Lines)
{
    public const string Source = "https://raw.githubusercontent.com/thomasramm/KameraControl/main/news.md";
    private static readonly HttpClient Client = new() { MaxResponseContentBufferSize = 65536 };
    private static readonly Regex LinkPattern = new(
        @"\[([^\[\]]+)\]\((https?://[^\s()]+)\)", RegexOptions.NonBacktracking | RegexOptions.IgnoreCase);
    public string Key => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string DisplayDate => Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    public bool ShouldShow(string? lastRead, bool hidden)
    {
        if (!TryDate(lastRead, out var previous)) return true;
        return Date > previous || (Date == previous && !hidden);
    }

    private static bool TryDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, ["yyyy-MM-dd", "dd.MM.yyyy"], CultureInfo.InvariantCulture,
            DateTimeStyles.None, out date);

    public static async Task<News?> FetchAsync(HttpClient? client = null)
    {
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var response = await (client ?? Client).GetAsync(Source, timeout.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            var text = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            return Parse(text);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException
            or InvalidOperationException or System.Net.Sockets.SocketException)
        {
            return null;
        }
    }

    public static News? Parse(string text)
    {
        using var reader = new StringReader(text);
        if (!TryDate(reader.ReadLine()?.TrimStart('\uFEFF').Trim(), out var date)) return null;
        List<NewsLine> lines = [];
        while (reader.ReadLine() is { } raw)
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            if (lines.Count >= 128 || line.Length > 4096) return null;
            int level = 0;
            while (level < line.Length && line[level] == '#') level++;
            if (level is >= 1 and <= 6 && level < line.Length && line[level] == ' ')
                line = line[(level + 1)..].TrimStart();
            else level = 0;
            List<NewsPart> parts = [];
            int start = 0;
            foreach (Match match in LinkPattern.Matches(line))
            {
                if (!Uri.TryCreate(match.Groups[2].Value, UriKind.Absolute, out var uri)
                    || uri.Scheme is not ("http" or "https") || uri.UserInfo.Length != 0) continue;
                if (match.Index > start) parts.Add(new(line[start..match.Index]));
                parts.Add(new(match.Groups[1].Value, uri));
                start = match.Index + match.Length;
            }
            if (start < line.Length) parts.Add(new(line[start..]));
            lines.Add(new(level, parts));
        }
        return lines.Count == 0 ? null : new News(date, lines);
    }
}
