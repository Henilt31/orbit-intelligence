using System.Text.RegularExpressions;

namespace Orbit.Core.Intelligence;

internal static class OrbitAnswerCompressor
{
    private const int MaxBrief = 90;

    public static string ToBrief(string question, string fullText)
    {
        var q = (question ?? "").Trim();
        var full = Regex.Replace((fullText ?? "").Trim(), @"\s+", " ");
        if (full.Length == 0) return full;

        if (Regex.IsMatch(q, @"how many", RegexOptions.IgnoreCase))
        {
            var m = Regex.Match(full,
                @"\b(\d{1,3})\s+(teams?|players?|countries?|states?|members?|people|years?|matches?)\b",
                RegexOptions.IgnoreCase);
            if (m.Success)
            {
                var subject = Regex.Match(q, @"how many\s+(?<s>.+?)(?:\s+(are|were|in|of|does))", RegexOptions.IgnoreCase);
                var topic = subject.Success ? subject.Groups["s"].Value.Trim() : "that";
                return $"There are {m.Groups[1].Value} {m.Groups[2].Value} in {topic}.";
            }
        }

        if (Regex.IsMatch(q, @"who won|winner|champion", RegexOptions.IgnoreCase))
        {
            var winner = ExtractWinner(full);
            if (winner is not null)
                return FormatWinnerReply(q, winner);
        }

        if (Regex.IsMatch(q, @"^(what|who) is\b", RegexOptions.IgnoreCase))
        {
            var first = FirstSentence(full);
            return TrimClean(first, MaxBrief);
        }

        if (Regex.IsMatch(q, @"^(when|where)\b", RegexOptions.IgnoreCase))
            return TrimClean(FirstSentence(full), MaxBrief);

        return TrimClean(FirstSentence(full), MaxBrief);
    }

    /// Complete sentences for voice — never cuts mid-clause like "written by."
    public static string ToVoiceBrief(string question, string fullText)
    {
        var q = (question ?? "").Trim();
        var full = Regex.Replace((fullText ?? "").Trim(), @"\s+", " ");
        if (full.Length == 0) return full;

        if (Regex.IsMatch(q, @"who won|winner|champion", RegexOptions.IgnoreCase))
        {
            var winner = ExtractWinner(full);
            if (winner is not null)
                return FormatWinnerReply(q, winner);
        }

        if (Regex.IsMatch(q, @"how many", RegexOptions.IgnoreCase))
        {
            var brief = ToBrief(q, full);
            if (!brief.Contains("…"))
                return brief;
        }

        if (Regex.IsMatch(q, @"^(what|who) is\b", RegexOptions.IgnoreCase))
            return FirstSentences(full, 2, 280);

        if (Regex.IsMatch(q, @"^(when|where|why|how)\b", RegexOptions.IgnoreCase))
            return FirstSentences(full, 2, 240);

        return FirstSentences(full, 2, 200);
    }

    private static string FirstSentences(string text, int count, int maxTotal)
    {
        var parts = new List<string>();
        var remaining = text.Trim();
        for (var i = 0; i < count && remaining.Length > 0; i++)
        {
            var m = Regex.Match(remaining, @"^(.+?[.!?])(?:\s+|$)");
            if (!m.Success)
            {
                parts.Add(remaining);
                break;
            }
            parts.Add(m.Groups[1].Value.Trim());
            remaining = remaining[m.Length..].TrimStart();
        }

        var joined = string.Join(" ", parts).Trim();
        if (joined.Length <= maxTotal) return joined;
        return TrimClean(joined, maxTotal);
    }

    private static string? ExtractWinner(string full)
    {
        var patterns = new[]
        {
            @"(?<t>Royal Challengers Bengaluru|[A-Za-z][A-Za-z0-9 .&'-]{1,48}?)\s+won the\s+(?:match|final|trophy|title|cup)",
            @"was won by (?:the )?(?<t>Royal Challengers Bengaluru|[A-Za-z][A-Za-z0-9 .&'-]{1,48}?)(?:\.|,| after| to)",
            @"(?<t>Royal Challengers Bengaluru|[A-Za-z][A-Za-z0-9 .&'-]{1,48}?)\s+won\b",
            @"champions?(?:\s+were)?\s+(?<t>Royal Challengers Bengaluru|[A-Za-z][A-Za-z0-9 .&'-]{1,48}?)(?:\.|,)",
        };

        foreach (var p in patterns)
        {
            var m = Regex.Match(full, p, RegexOptions.IgnoreCase);
            if (!m.Success) continue;
            var team = CleanTeamName(m.Groups["t"].Value);
            if (team.Length >= 2 && !IsNoiseTeam(team)) return team;
        }
        return null;
    }

    private static bool IsNoiseTeam(string team)
    {
        var t = team.ToLowerInvariant();
        return t is "the" or "it" or "they" or "this" or "that" or "match" or "final";
    }

    private static string CleanTeamName(string raw)
    {
        var t = raw.Trim().TrimEnd('.', ',', ';');
        t = Regex.Replace(t, @"\s+", " ");
        return t;
    }

    private static string ShortTeam(string team)
    {
        if (Regex.IsMatch(team, @"Royal Challengers", RegexOptions.IgnoreCase)) return "RCB";
        if (team.Equals("Bengaluru", StringComparison.OrdinalIgnoreCase)) return "RCB";
        if (Regex.IsMatch(team, @"Punjab Kings", RegexOptions.IgnoreCase)) return "Punjab Kings";
        if (Regex.IsMatch(team, @"Chennai Super Kings", RegexOptions.IgnoreCase)) return "CSK";
        if (Regex.IsMatch(team, @"Mumbai Indians", RegexOptions.IgnoreCase)) return "MI";
        if (Regex.IsMatch(team, @"Kolkata Knight Riders", RegexOptions.IgnoreCase)) return "KKR";
        return team;
    }

    private static string FormatWinnerReply(string question, string team)
    {
        var year = Regex.Match(question, @"\b(20\d{2})\b");
        var yearStr = year.Success ? year.Groups[1].Value : "";
        var shortName = ShortTeam(team);

        if (Regex.IsMatch(question, @"\bIPL\b", RegexOptions.IgnoreCase))
        {
            return yearStr.Length > 0
                ? $"{shortName} won the IPL in {yearStr}."
                : $"{shortName} won the IPL.";
        }
        if (Regex.IsMatch(question, @"\bmatch\b", RegexOptions.IgnoreCase))
        {
            return yearStr.Length > 0
                ? $"{shortName} won the match in {yearStr}."
                : $"{shortName} won the match.";
        }
        if (Regex.IsMatch(question, @"\bfinal\b", RegexOptions.IgnoreCase))
            return $"{shortName} won the final.";

        return yearStr.Length > 0
            ? $"{shortName} won in {yearStr}."
            : $"{shortName} won.";
    }

    private static string FirstSentence(string text)
    {
        var m = Regex.Match(text, @"^(.+?[.!?])(?:\s|$)");
        return m.Success ? m.Groups[1].Value.Trim() : text;
    }

    private static string TrimClean(string text, int max)
    {
        if (text.Length <= max) return text.TrimEnd();
        var chunk = text[..max];
        var lastPeriod = chunk.LastIndexOfAny(['.', '!', '?']);
        if (lastPeriod > 40)
            return chunk[..(lastPeriod + 1)].Trim();
        var lastSpace = chunk.LastIndexOf(' ');
        if (lastSpace > 30) chunk = chunk[..lastSpace];
        return chunk.TrimEnd('.', ',', ';', ':').Trim() + ".";
    }
}
