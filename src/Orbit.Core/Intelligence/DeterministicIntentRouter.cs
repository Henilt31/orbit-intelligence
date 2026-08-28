using System.Text.RegularExpressions;
using Orbit.Core.Memory;

namespace Orbit.Core.Intelligence;

public sealed class DeterministicIntentRouter
{
    public IntentPlan Route(string raw, WorkingMemory memory)
    {
        var text = Normalize(raw);

        if (IsCancel(text))
            return new IntentPlan { Intent = "system.cancel", SpokenPreview = "Cancelling." };

        if (TryOpenApp(text, out var app))
        {
            return new IntentPlan
            {
                Intent = "application.open",
                SpokenPreview = $"Open {app}.",
                Steps = [new CapabilityCall { CapabilityId = "app.open", Args = { ["name"] = app } }]
            };
        }

        if (TryCloseApp(text, out var closeApp))
        {
            return new IntentPlan
            {
                Intent = "application.close",
                SpokenPreview = $"Close {closeApp}.",
                Steps = [new CapabilityCall { CapabilityId = "app.close", Args = { ["name"] = closeApp } }]
            };
        }

        if (TryType(text, out var typed))
        {
            return new IntentPlan
            {
                Intent = "ui.type",
                SpokenPreview = "Type into the active editor.",
                Steps = [new CapabilityCall { CapabilityId = "ui.type", Args = { ["text"] = typed } }]
            };
        }

        if (TrySave(text, memory, out var savePath, out var contentHint))
        {
            var args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["path"] = savePath
            };
            if (!string.IsNullOrWhiteSpace(contentHint))
                args["content"] = contentHint;
            return new IntentPlan
            {
                Intent = "filesystem.write",
                SpokenPreview = $"Save to {savePath}.",
                NeedsConfirmation = true,
                Steps = [new CapabilityCall { CapabilityId = "filesystem.write", Args = args }]
            };
        }

        if (TryClipboardWrite(text, out var clip))
        {
            return new IntentPlan
            {
                Intent = "clipboard.write",
                SpokenPreview = "Copy to clipboard.",
                Steps = [new CapabilityCall { CapabilityId = "clipboard.write", Args = { ["text"] = clip } }]
            };
        }

        if (Regex.IsMatch(text, @"^(read|show)( (the |my )?clipboard)?$|^(what('?s| is) on (the |my )?clipboard)$", RegexOptions.IgnoreCase))
        {
            return new IntentPlan
            {
                Intent = "clipboard.read",
                SpokenPreview = "Read the clipboard.",
                Steps = [new CapabilityCall { CapabilityId = "clipboard.read" }]
            };
        }

        if (TrySpotlight(text, out var query))
        {
            return new IntentPlan
            {
                Intent = "index.search",
                SpokenPreview = $"Searching for {query}.",
                Steps = [new CapabilityCall { CapabilityId = "index.search", Args = { ["query"] = query } }]
            };
        }

        var nl = Orbit.Core.Index.OrbitIndex.ExtractSearchQuery(text);
        if (nl != text && nl.Length > 1)
        {
            return new IntentPlan
            {
                Intent = "index.search",
                SpokenPreview = $"Searching for {nl}.",
                Steps = [new CapabilityCall { CapabilityId = "index.search", Args = { ["query"] = nl } }]
            };
        }

        if (Regex.IsMatch(text, @"^open (windows )?settings$"))
        {
            return new IntentPlan
            {
                Intent = "windows.open_settings",
                SpokenPreview = "Open Windows Settings.",
                Steps = [new CapabilityCall { CapabilityId = "windows.open_settings" }]
            };
        }

        if (Regex.IsMatch(text, @"^(what('?s| is) (this|wrong)|inspect( window)?)$"))
        {
            return new IntentPlan
            {
                Intent = "ui.inspect",
                SpokenPreview = "Inspect the active window.",
                Steps = [new CapabilityCall { CapabilityId = "ui.inspect" }]
            };
        }

        if (Regex.IsMatch(text, @"^(what('?s| is) the time|what time is it|time)$", RegexOptions.IgnoreCase))
        {
            var now = DateTime.Now.ToString("h:mm tt");
            return new IntentPlan { Intent = "conversation.time", SpokenPreview = $"It's {now}." };
        }

        if (Regex.IsMatch(text, @"^(what('?s| is) (the )?date|what day is it|today('?s)? date)$", RegexOptions.IgnoreCase))
        {
            var d = DateTime.Now.ToString("dddd, MMMM d");
            return new IntentPlan { Intent = "conversation.date", SpokenPreview = $"Today is {d}." };
        }

        if (Regex.IsMatch(text, @"^(what day is tomorrow|tomorrow('?s)? date)$", RegexOptions.IgnoreCase))
        {
            var d = DateTime.Now.AddDays(1).ToString("dddd, MMMM d");
            return new IntentPlan { Intent = "conversation.tomorrow", SpokenPreview = $"Tomorrow is {d}." };
        }

        if (Regex.IsMatch(text, @"\b(time ?zone|timezone)\b", RegexOptions.IgnoreCase))
        {
            var tz = TimeZoneInfo.Local;
            var offset = tz.BaseUtcOffset;
            var sign = offset >= TimeSpan.Zero ? "+" : "-";
            var hrs = Math.Abs(offset.Hours);
            var mins = Math.Abs(offset.Minutes);
            var off = mins > 0 ? $"{sign}{hrs}:{mins:D2}" : $"{sign}{hrs}";
            return new IntentPlan
            {
                Intent = "conversation.timezone",
                SpokenPreview = $"Your time zone is {tz.DisplayName}, UTC {off}."
            };
        }

        if (OrbitWeather.LooksLikeWeatherQuery(text))
        {
            return new IntentPlan
            {
                Intent = "weather.query",
                SpokenPreview = "Checking the weather…",
                Steps = [new CapabilityCall { CapabilityId = "weather.current", Args = { ["query"] = text } }]
            };
        }

        if (Regex.IsMatch(text, @"^(good morning|good afternoon|good evening|good night)$", RegexOptions.IgnoreCase))
        {
            return new IntentPlan
            {
                Intent = "conversation.greeting",
                SpokenPreview = OrbitVoicePhrases.Greeting()
            };
        }

        if (Regex.IsMatch(text, @"^(how are you|how('?re| are) you doing)$", RegexOptions.IgnoreCase))
        {
            return new IntentPlan
            {
                Intent = "conversation.howareyou",
                SpokenPreview = "I'm doing well. Ready to help whenever you need me."
            };
        }

        if (Regex.IsMatch(text, @"^(tell me a joke|say something funny|joke)$", RegexOptions.IgnoreCase))
        {
            var jokes = new[]
            {
                "Why do programmers prefer dark mode? Because light attracts bugs.",
                "I would tell you a UDP joke, but you might not get it.",
                "There are only ten types of people: those who understand binary and those who don't."
            };
            var joke = jokes[Random.Shared.Next(jokes.Length)];
            return new IntentPlan { Intent = "conversation.joke", SpokenPreview = joke };
        }

        if (Regex.IsMatch(text, @"^(flip a coin|coin flip)$", RegexOptions.IgnoreCase))
        {
            var side = Random.Shared.Next(2) == 0 ? "heads" : "tails";
            return new IntentPlan { Intent = "conversation.coin", SpokenPreview = $"It's {side}." };
        }

        if (Regex.IsMatch(text, @"^(pick a number|random number)$", RegexOptions.IgnoreCase))
        {
            var n = Random.Shared.Next(1, 101);
            return new IntentPlan { Intent = "conversation.random", SpokenPreview = $"I picked {n}." };
        }

        if (Regex.IsMatch(text, @"^(hi|hello|hey|hey orbit)$", RegexOptions.IgnoreCase))
        {
            return new IntentPlan { Intent = "conversation.hello", SpokenPreview = OrbitVoicePhrases.Greeting() };
        }

        if (Regex.IsMatch(text, @"^(thanks|thank you)$", RegexOptions.IgnoreCase))
        {
            return new IntentPlan { Intent = "conversation.thanks", SpokenPreview = "You're welcome." };
        }

        if (Regex.IsMatch(text, @"^(who are you|what are you|help)$", RegexOptions.IgnoreCase))
        {
            return new IntentPlan
            {
                Intent = "conversation.help",
                SpokenPreview = "I'm Orbit, your voice assistant on Windows. Ask me about weather, time, facts, math, or say open an app."
            };
        }

        if (OrbitDictionary.LooksLikeDictionaryQuery(text))
        {
            return new IntentPlan
            {
                Intent = "dictionary.lookup",
                SpokenPreview = "Looking that up…",
                Steps = [new CapabilityCall { CapabilityId = "knowledge.answer", Args = { ["query"] = text } }]
            };
        }

        if (OrbitMathSolver.TrySolve(text, out var mathAnswer))
        {
            return new IntentPlan
            {
                Intent = "conversation.math",
                SpokenPreview = mathAnswer
            };
        }

        if (OrbitKnowledge.LooksLikeQuestion(text))
        {
            return new IntentPlan
            {
                Intent = "knowledge.query",
                SpokenPreview = "Looking that up…",
                Steps = [new CapabilityCall { CapabilityId = "knowledge.answer", Args = { ["query"] = text } }]
            };
        }

        return new IntentPlan
        {
            Intent = "conversation.fallback",
            SpokenPreview = "I can open apps, type, save files, search, and inspect windows.",
            Steps = []
        };
    }

    public static string Normalize(string raw)
    {
        var t = (raw ?? "").Trim();
        t = Regex.Replace(t, @"\s+", " ");
        return t;
    }

    private static bool IsCancel(string text)
        => Regex.IsMatch(text, @"^(cancel|stop|never ?mind|abort)$", RegexOptions.IgnoreCase);

    private static bool TryOpenApp(string text, out string app)
    {
        app = "";
        var m = Regex.Match(text, @"^(open|launch|start)\s+(?<app>.+)$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        app = m.Groups["app"].Value.Trim().Trim('"');
        if (app.StartsWith("the ", StringComparison.OrdinalIgnoreCase))
            app = app[4..];
        return app.Length > 0;
    }

    private static bool TryCloseApp(string text, out string app)
    {
        app = "";
        var m = Regex.Match(text, @"^(close|quit|exit)\s+(?<app>.+)$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        app = m.Groups["app"].Value.Trim();
        return app.Length > 0;
    }

    private static bool TryType(string text, out string typed)
    {
        typed = "";
        var m = Regex.Match(text, @"^(type|write|enter)\s+(?<text>.+)$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        typed = m.Groups["text"].Value.Trim().Trim('"');
        return typed.Length > 0;
    }

    private static bool TrySave(string text, WorkingMemory memory, out string path, out string content)
    {
        path = "";
        content = memory.ResolveThis() ?? "";
        var m = Regex.Match(
            text,
            @"^save(\s+this)?(\s+to)?(\s+(my\s+)?)?(?<place>desktop|documents|downloads|temp)?(\s+as)?\s+(?<name>.+)$",
            RegexOptions.IgnoreCase);
        if (!m.Success)
        {
            m = Regex.Match(text, @"^save(\s+this)?\s+as\s+(?<name>.+)$", RegexOptions.IgnoreCase);
            if (!m.Success) return false;
        }

        var name = m.Groups["name"].Value.Trim().Trim('"');
        if (name.StartsWith("orbit-test", StringComparison.OrdinalIgnoreCase) == false
            && !name.Contains('.'))
        {
            // keep as given
        }
        if (string.IsNullOrWhiteSpace(name)) return false;

        var place = m.Groups["place"].Success ? m.Groups["place"].Value.ToLowerInvariant() : "desktop";
        var folder = place switch
        {
            "documents" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "downloads" => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            "temp" => OrbitPaths.TestRoot,
            _ => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        path = Path.Combine(folder, name);
        return true;
    }

    private static bool TryClipboardWrite(string text, out string clip)
    {
        clip = "";
        var m = Regex.Match(text, @"^(copy|clipboard)\s+(?<text>.+)$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        clip = m.Groups["text"].Value.Trim();
        return clip.Length > 0;
    }

    private static bool TrySpotlight(string text, out string query)
    {
        query = "";
        var m = Regex.Match(text, @"^(find|search|look for)\s+(?<q>.+)$", RegexOptions.IgnoreCase);
        if (!m.Success) return false;
        query = m.Groups["q"].Value.Trim();
        return query.Length > 0;
    }
}
