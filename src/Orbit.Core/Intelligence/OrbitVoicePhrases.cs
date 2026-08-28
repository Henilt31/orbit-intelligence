using System.Text.RegularExpressions;

namespace Orbit.Core.Intelligence;

/// Natural phrasing for voice assistant display and speech.
public static class OrbitVoicePhrases
{
    private const int MaxSpeechChars = 240;
    private const int MaxDisplayChars = 420;

    public static string ForDisplay(string question, string answer, string? detail = null)
    {
        var q = FormatQuestion(question);
        var a = BuildAnswer(question, answer, detail, MaxDisplayChars);
        return string.IsNullOrWhiteSpace(a) ? q : $"{q}\n{a}";
    }

    public static string ForSpeech(string question, string answer, string? detail = null)
    {
        var a = BuildAnswer(question, answer, detail, MaxSpeechChars);
        return string.IsNullOrWhiteSpace(a) ? "I couldn't find a clear answer." : a;
    }

    private static string BuildAnswer(string question, string brief, string? detail, int maxChars)
    {
        var source = PickSource(brief, detail);
        var voice = OrbitAnswerCompressor.ToVoiceBrief(question, source);
        return TrimAtSentenceEnd(voice, maxChars);
    }

    private static string PickSource(string brief, string? detail)
    {
        if (!string.IsNullOrWhiteSpace(detail) && detail!.Length > (brief?.Length ?? 0))
            return detail.Trim();
        return (brief ?? "").Trim();
    }

    private static string FormatQuestion(string question)
    {
        var q = Regex.Replace((question ?? "").Trim(), @"\s+", " ");
        if (q.Length == 0) return "You asked:";
        if (!q.EndsWith('?')) q += "?";
        if (char.IsLower(q[0])) q = char.ToUpper(q[0]) + q[1..];
        return q;
    }

    private static string TrimAtSentenceEnd(string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        var t = Regex.Replace(text.Trim(), @"\s+", " ");
        if (t.Length <= max) return EnsureEndsWell(t);

        var chunk = t[..max];
        var lastPeriod = chunk.LastIndexOfAny(['.', '!', '?']);
        if (lastPeriod > 50)
            return chunk[..(lastPeriod + 1)].Trim();

        var lastSpace = chunk.LastIndexOf(' ');
        if (lastSpace > 40)
            chunk = chunk[..lastSpace];

        return EnsureEndsWell(chunk.TrimEnd(',', ';', ':'));
    }

    private static string EnsureEndsWell(string text)
    {
        if (text.Length == 0) return text;
        if (text.EndsWith('.') || text.EndsWith('!') || text.EndsWith('?')) return text;
        return text + ".";
    }

    public static string Greeting()
    {
        var hour = DateTime.Now.Hour;
        if (hour < 12) return "Good morning. What can I help you with?";
        if (hour < 17) return "Good afternoon. What can I help you with?";
        if (hour < 21) return "Good evening. What can I help you with?";
        return "Good night. What can I help you with?";
    }
}
