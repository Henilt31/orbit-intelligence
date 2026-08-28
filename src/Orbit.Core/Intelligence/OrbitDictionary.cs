using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Orbit.Core.Intelligence;

public static class OrbitDictionary
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("OrbitIntelligence/1.0 (Windows; personal assistant)");
        return c;
    }

    public static bool LooksLikeDictionaryQuery(string text)
        => TryExtractTerm(text, out _);

    public static bool TryExtractTerm(string text, out string term)
    {
        term = "";
        var t = Regex.Replace((text ?? "").Trim(), @"\s+", " ");
        if (t.Length < 2) return false;

        var patterns = new[]
        {
            @"^(?<w>.+?)\s+meaning\??$",
            @"^meaning\s+of\s+(?:the\s+word\s+)?(?<w>.+?)\??$",
            @"^define\s+(?:the\s+word\s+)?(?<w>.+?)\??$",
            @"^(?<w>.+?)\s+definition\??$",
            @"^what\s+does\s+(?<w>.+?)\s+mean\??$",
            @"^what(?:'s| is)\s+(?:the\s+)?meaning\s+of\s+(?<w>.+?)\??$",
            @"^dictionary\s+(?<w>.+?)\??$",
            @"^explain\s+(?:the\s+meaning\s+of\s+)?(?<w>.+?)\??$",
            @"^what(?:'s| is)\s+(?<w>.+?)\s+in\s+english\??$",
        };

        foreach (var pattern in patterns)
        {
            var m = Regex.Match(t, pattern, RegexOptions.IgnoreCase);
            if (!m.Success) continue;
            term = CleanTerm(m.Groups["w"].Value);
            if (term.Length > 0) return true;
        }

        return false;
    }

    private static string CleanTerm(string raw)
    {
        var t = raw.Trim().Trim('"', '\'', '?', '.', ',', ';', ':');
        t = Regex.Replace(t, @"^(the\s+word\s+)", "", RegexOptions.IgnoreCase);
        return t.Trim();
    }

    public static async Task<KnowledgeAnswer?> LookupAsync(string query, CancellationToken cancellationToken = default)
    {
        if (!TryExtractTerm(query, out var term) || term.Length < 1)
            return null;

        var dict = await TryDictionaryApiAsync(term, cancellationToken).ConfigureAwait(false);
        if (dict is not null) return dict;

        return await TryWikipediaSummaryAsync(term, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<KnowledgeAnswer?> TryDictionaryApiAsync(string term, CancellationToken ct)
    {
        try
        {
            var url = "https://api.dictionaryapi.dev/api/v2/entries/en/" + Uri.EscapeDataString(term);
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
                return null;

            var entry = doc.RootElement[0];
            var word = entry.TryGetProperty("word", out var w) ? w.GetString() ?? term : term;
            var phonetic = entry.TryGetProperty("phonetic", out var ph) ? ph.GetString() : null;
            if (string.IsNullOrWhiteSpace(phonetic) && entry.TryGetProperty("phonetics", out var phonetics))
            {
                foreach (var p in phonetics.EnumerateArray())
                {
                    if (p.TryGetProperty("text", out var pt) && pt.GetString() is { Length: > 0 } s)
                    {
                        phonetic = s;
                        break;
                    }
                }
            }

            var lines = new List<string>();
            var detailLines = new List<string>();
            int meaningCount = 0;

            if (entry.TryGetProperty("meanings", out var meanings))
            {
                foreach (var meaning in meanings.EnumerateArray())
                {
                    if (meaningCount >= 3) break;
                    var part = meaning.TryGetProperty("partOfSpeech", out var pos) ? pos.GetString() : null;
                    if (!meaning.TryGetProperty("definitions", out var defs)) continue;

                    foreach (var def in defs.EnumerateArray())
                    {
                        if (meaningCount >= 3) break;
                        var definition = def.TryGetProperty("definition", out var d) ? d.GetString() : null;
                        if (string.IsNullOrWhiteSpace(definition)) continue;

                        var example = def.TryGetProperty("example", out var ex) ? ex.GetString() : null;
                        var label = string.IsNullOrWhiteSpace(part) ? word : $"{word} ({part})";
                        var line = $"{label}: {definition.Trim()}";
                        lines.Add(line);
                        detailLines.Add(line);
                        if (!string.IsNullOrWhiteSpace(example))
                            detailLines.Add($"Example: {example.Trim()}");

                        meaningCount++;
                        break;
                    }
                }
            }

            if (lines.Count == 0) return null;

            var header = word!;
            if (!string.IsNullOrWhiteSpace(phonetic))
                header += " " + phonetic;

            var text = header + "\n" + lines[0];
            if (lines.Count > 1)
                text += "\n" + lines[1];

            var detail = header + "\n" + string.Join("\n", detailLines);
            var browse = Uri.EscapeDataString(word!.Replace(' ', '-'));

            return new KnowledgeAnswer
            {
                Text = text.Trim(),
                DetailText = detail.Trim(),
                Source = "Dictionary",
                DetailUrl = $"https://www.dictionary.com/browse/{browse}"
            };
        }
        catch
        {
            return null;
        }
    }

    private static async Task<KnowledgeAnswer?> TryWikipediaSummaryAsync(string term, CancellationToken ct)
    {
        try
        {
            var summaryUrl = "https://en.wikipedia.org/api/rest_v1/page/summary/" + Uri.EscapeDataString(term);
            using var resp = await Http.GetAsync(summaryUrl, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var extract = doc.RootElement.TryGetProperty("extract", out var ex) ? ex.GetString() : null;
            if (string.IsNullOrWhiteSpace(extract)) return null;

            string? image = null;
            if (doc.RootElement.TryGetProperty("thumbnail", out var thumb)
                && thumb.TryGetProperty("source", out var src))
                image = src.GetString();

            string? detailUrl = null;
            if (doc.RootElement.TryGetProperty("content_urls", out var urls)
                && urls.TryGetProperty("desktop", out var desktop)
                && desktop.TryGetProperty("page", out var page))
                detailUrl = page.GetString();

            var full = extract.Trim();
            var brief = FirstSentence(full);
            if (brief.Length > 220)
                brief = brief[..217].TrimEnd() + "…";

            return new KnowledgeAnswer
            {
                Text = $"{term}: {brief}",
                DetailText = full,
                ImageUrl = image,
                Source = "Wikipedia",
                DetailUrl = detailUrl
            };
        }
        catch
        {
            return null;
        }
    }

    private static string FirstSentence(string text)
    {
        var m = Regex.Match(text, @"^(.+?[.!?])(?:\s|$)");
        return m.Success ? m.Groups[1].Value.Trim() : text;
    }
}
