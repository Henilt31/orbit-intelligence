using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Orbit.Core.Intelligence;

public static class OrbitKnowledge
{
    private static readonly HttpClient Http = CreateClient();

    private static readonly Dictionary<string, string> StockSymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["apple"] = "AAPL", ["aapl"] = "AAPL",
        ["microsoft"] = "MSFT", ["msft"] = "MSFT",
        ["google"] = "GOOGL", ["alphabet"] = "GOOGL", ["googl"] = "GOOGL",
        ["amazon"] = "AMZN", ["amzn"] = "AMZN",
        ["tesla"] = "TSLA", ["tsla"] = "TSLA",
        ["nvidia"] = "NVDA", ["nvda"] = "NVDA",
        ["meta"] = "META", ["facebook"] = "META",
        ["netflix"] = "NFLX", ["nflx"] = "NFLX",
        ["intel"] = "INTC", ["intc"] = "INTC",
        ["amd"] = "AMD",
        ["ibm"] = "IBM",
        ["oracle"] = "ORCL", ["orcl"] = "ORCL",
        ["disney"] = "DIS", ["dis"] = "DIS",
        ["coca cola"] = "KO", ["coke"] = "KO",
        ["walmart"] = "WMT", ["wmt"] = "WMT",
        ["jpmorgan"] = "JPM", ["jpm"] = "JPM",
        ["visa"] = "V",
        ["paypal"] = "PYPL", ["pypl"] = "PYPL",
        ["uber"] = "UBER",
        ["airbnb"] = "ABNB", ["abnb"] = "ABNB",
        ["reliance"] = "RELIANCE.NS",
        ["tata"] = "TATASTEEL.NS",
    };

    private static readonly Dictionary<string, string> StockDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AAPL"] = "apple.com", ["MSFT"] = "microsoft.com", ["GOOGL"] = "google.com",
        ["AMZN"] = "amazon.com", ["TSLA"] = "tesla.com", ["NVDA"] = "nvidia.com",
        ["META"] = "meta.com", ["NFLX"] = "netflix.com", ["INTC"] = "intel.com",
        ["AMD"] = "amd.com", ["IBM"] = "ibm.com", ["ORCL"] = "oracle.com",
        ["DIS"] = "disney.com", ["KO"] = "coca-cola.com", ["WMT"] = "walmart.com",
        ["JPM"] = "jpmorganchase.com", ["V"] = "visa.com", ["PYPL"] = "paypal.com",
        ["UBER"] = "uber.com", ["ABNB"] = "airbnb.com",
    };

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(14) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("OrbitIntelligence/1.0 (Windows; personal assistant)");
        return c;
    }

    public static async Task<KnowledgeAnswer?> AskAsync(string question, CancellationToken cancellationToken = default)
    {
        var q = ExpandQuery(question);
        if (q.Length < 2) return null;

        if (OrbitDictionary.LooksLikeDictionaryQuery(question))
        {
            var dict = await OrbitDictionary.LookupAsync(question, cancellationToken).ConfigureAwait(false);
            if (dict is not null) return dict;
        }

        if (LooksLikeStockQuery(q))
        {
            var stock = await TryStockAsync(q, cancellationToken).ConfigureAwait(false);
            if (stock is not null) return stock;
        }

        var wiki = await TryWikipediaAsync(q, question, cancellationToken).ConfigureAwait(false);
        if (wiki is not null) return wiki;

        return await TryDuckDuckGoAsync(q, question, cancellationToken).ConfigureAwait(false);
    }

    private static string RefineSearchQuery(string question, string expanded)
    {
        if (Regex.IsMatch(question, @"who won|winner|champion", RegexOptions.IgnoreCase))
        {
            var year = Regex.Match(question, @"\b(20\d{2})\b");
            if (Regex.IsMatch(question, @"\bIPL\b", RegexOptions.IgnoreCase))
                return year.Success
                    ? $"Indian Premier League {year.Groups[1].Value} final"
                    : "Indian Premier League final";
            if (year.Success)
                return $"{expanded} final winner {year.Groups[1].Value}";
            return $"{expanded} final winner";
        }
        return expanded;
    }

    private static async Task<string?> TryFetchLongExtract(string title, int sentences, CancellationToken ct)
    {
        try
        {
            var url =
                "https://en.wikipedia.org/w/api.php?action=query&prop=extracts&explaintext=1" +
                $"&exsentences={sentences}&titles={Uri.EscapeDataString(title)}&format=json&origin=*";
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var pages = doc.RootElement.GetProperty("query").GetProperty("pages");
            foreach (var page in pages.EnumerateObject())
            {
                if (page.Value.TryGetProperty("extract", out var ex))
                    return ex.GetString();
            }
        }
        catch { }
        return null;
    }

    public static bool LooksLikeQuestion(string text)
    {
        var t = (text ?? "").Trim();
        if (t.Length < 2) return false;
        if (OrbitMathSolver.CanSolve(t)) return true;
        if (OrbitDictionary.LooksLikeDictionaryQuery(t)) return true;
        if (t.Length < 4) return false;
        if (Regex.IsMatch(t, @"^(open|close|launch|start|type|save|find|search|copy)\s", RegexOptions.IgnoreCase))
            return false;
        return Regex.IsMatch(t,
            @"\?|^(how|what|who|when|where|why|which|tell me|explain|describe|is there|are there|can you|do you|does|how many|how much)\b",
            RegexOptions.IgnoreCase)
            || LooksLikeStockQuery(t);
    }

    public static bool LooksLikeStockQuery(string text)
        => Regex.IsMatch(text ?? "",
            @"\b(stock|share|shares|price|trading|market cap|ticker)\b",
            RegexOptions.IgnoreCase);

    private static string ExpandQuery(string question)
    {
        var q = Regex.Replace(question.Trim(), @"\s+", " ");
        if (Regex.IsMatch(q, @"\bIPL\b", RegexOptions.IgnoreCase))
            q = Regex.Replace(q, @"\bIPL\b", "Indian Premier League", RegexOptions.IgnoreCase);
        if (Regex.IsMatch(q, @"\bNBA\b", RegexOptions.IgnoreCase))
            q = Regex.Replace(q, @"\bNBA\b", "National Basketball Association", RegexOptions.IgnoreCase);
        return q;
    }

    private static async Task<KnowledgeAnswer?> TryStockAsync(string query, CancellationToken ct)
    {
        var symbol = ExtractStockSymbol(query);
        if (symbol is null) return null;

        try
        {
            var url = $"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(symbol)}?interval=1d&range=1d";
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var result = doc.RootElement.GetProperty("chart").GetProperty("result");
            if (result.GetArrayLength() == 0) return null;
            var meta = result[0].GetProperty("meta");
            var price = meta.GetProperty("regularMarketPrice").GetDouble();
            var currency = meta.TryGetProperty("currency", out var cur) ? cur.GetString() ?? "USD" : "USD";
            var changePct = meta.TryGetProperty("regularMarketChangePercent", out var cp) ? cp.GetDouble() : 0;
            var name = meta.TryGetProperty("shortName", out var sn) ? sn.GetString() : symbol;
            var sym = meta.TryGetProperty("symbol", out var symEl) ? symEl.GetString() ?? symbol : symbol;

            var sign = changePct >= 0 ? "+" : "";
            var brief = $"{name} is {FormatMoney(price, currency)} ({sign}{changePct:F2}%).";
            var detailUrl = $"https://finance.yahoo.com/quote/{sym}";
            var logo = StockLogoUrl(sym);

            return new KnowledgeAnswer
            {
                Text = brief,
                DetailText = $"{name} ({sym}) — {FormatMoney(price, currency)}, change {sign}{changePct:F2}% today.",
                ImageUrl = logo,
                Source = "Yahoo Finance",
                DetailUrl = detailUrl
            };
        }
        catch { return null; }
    }

    private static string? ExtractStockSymbol(string query)
    {
        foreach (var kv in StockSymbols.OrderByDescending(k => k.Key.Length))
        {
            if (Regex.IsMatch(query, $@"\b{Regex.Escape(kv.Key)}\b", RegexOptions.IgnoreCase))
                return kv.Value;
        }
        var m = Regex.Match(query, @"\b([A-Z]{1,5})(?:\.[A-Z]{1,2})?\b");
        if (m.Success && m.Groups[1].Value.Length >= 2)
            return m.Groups[0].Value;
        return null;
    }

    private static string? StockLogoUrl(string symbol)
    {
        var baseSym = symbol.Split('.')[0];
        if (StockDomains.TryGetValue(baseSym, out var domain))
            return $"https://logo.clearbit.com/{domain}";
        return null;
    }

    private static string FormatMoney(double price, string currency)
    {
        if (currency.Equals("INR", StringComparison.OrdinalIgnoreCase))
            return $"₹{price:N2}";
        if (currency.Equals("USD", StringComparison.OrdinalIgnoreCase))
            return $"${price:F2}";
        return $"{price:N2} {currency}";
    }

    private static async Task<KnowledgeAnswer?> TryWikipediaAsync(string query, string originalQuestion, CancellationToken ct)
    {
        try
        {
            var searchQ = RefineSearchQuery(originalQuestion, query);
            var searchUrl =
                "https://en.wikipedia.org/w/api.php?action=query&list=search&srsearch=" +
                Uri.EscapeDataString(searchQ) + "&format=json&origin=*&srlimit=1";
            using var searchResp = await Http.GetAsync(searchUrl, ct).ConfigureAwait(false);
            if (!searchResp.IsSuccessStatusCode) return null;
            using var searchDoc = JsonDocument.Parse(await searchResp.Content.ReadAsStringAsync(ct));
            var items = searchDoc.RootElement.GetProperty("query").GetProperty("search");
            if (items.GetArrayLength() == 0) return null;
            var title = items[0].GetProperty("title").GetString();
            if (string.IsNullOrWhiteSpace(title)) return null;

            var summaryUrl = "https://en.wikipedia.org/api/rest_v1/page/summary/" + Uri.EscapeDataString(title);
            using var sumResp = await Http.GetAsync(summaryUrl, ct).ConfigureAwait(false);
            if (!sumResp.IsSuccessStatusCode) return null;
            using var sumDoc = JsonDocument.Parse(await sumResp.Content.ReadAsStringAsync(ct));
            var extract = sumDoc.RootElement.TryGetProperty("extract", out var ex) ? ex.GetString() : null;
            if (string.IsNullOrWhiteSpace(extract)) return null;

            string? image = null;
            if (sumDoc.RootElement.TryGetProperty("thumbnail", out var thumb)
                && thumb.TryGetProperty("source", out var src))
                image = src.GetString();

            string? detailUrl = null;
            if (sumDoc.RootElement.TryGetProperty("content_urls", out var urls)
                && urls.TryGetProperty("desktop", out var desktop)
                && desktop.TryGetProperty("page", out var page))
                detailUrl = page.GetString();

            var full = extract.Trim();
            if (Regex.IsMatch(originalQuestion, @"who won|winner|champion", RegexOptions.IgnoreCase))
            {
                var longText = await TryFetchLongExtract(title, 20, ct).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(longText))
                    full = longText.Trim();
            }

            var brief = OrbitAnswerCompressor.ToBrief(originalQuestion, full);

            return new KnowledgeAnswer
            {
                Text = brief,
                DetailText = full,
                ImageUrl = image,
                Source = "Wikipedia · " + title,
                DetailUrl = detailUrl ?? $"https://en.wikipedia.org/wiki/{Uri.EscapeDataString(title.Replace(' ', '_'))}"
            };
        }
        catch { return null; }
    }

    private static async Task<KnowledgeAnswer?> TryDuckDuckGoAsync(string query, string originalQuestion, CancellationToken ct)
    {
        try
        {
            var url = "https://api.duckduckgo.com/?q=" + Uri.EscapeDataString(query) +
                      "&format=json&no_redirect=1&skip_disambig=1";
            using var resp = await Http.GetAsync(url, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;
            var text = root.TryGetProperty("AbstractText", out var abs) ? abs.GetString() : null;
            if (string.IsNullOrWhiteSpace(text) && root.TryGetProperty("RelatedTopics", out var topics))
            {
                foreach (var topic in topics.EnumerateArray())
                {
                    if (topic.TryGetProperty("Text", out var t) && t.GetString() is { Length: > 10 } s)
                    {
                        text = s;
                        break;
                    }
                }
            }
            if (string.IsNullOrWhiteSpace(text)) return null;

            string? image = root.TryGetProperty("Image", out var img) ? img.GetString() : null;
            if (!string.IsNullOrWhiteSpace(image) && image.StartsWith("/"))
                image = "https://duckduckgo.com" + image;

            var source = root.TryGetProperty("AbstractSource", out var src) ? src.GetString() : "DuckDuckGo";
            var full = text.Trim();
            var brief = OrbitAnswerCompressor.ToBrief(originalQuestion, full);
            var detailUrl = root.TryGetProperty("AbstractURL", out var absUrl) ? absUrl.GetString() : null;
            if (string.IsNullOrWhiteSpace(detailUrl))
                detailUrl = "https://duckduckgo.com/?q=" + Uri.EscapeDataString(query);

            return new KnowledgeAnswer
            {
                Text = brief,
                DetailText = full,
                ImageUrl = image,
                Source = source,
                DetailUrl = detailUrl
            };
        }
        catch { return null; }
    }
}
