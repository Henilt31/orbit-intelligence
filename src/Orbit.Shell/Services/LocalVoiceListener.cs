using System.Globalization;
using System.IO;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;
using Orbit.Core;

namespace Orbit.Shell.Services;

public sealed class LocalVoiceListener : IDisposable
{
    private static readonly string[] WakePhrases =
    [
        "hey orbit", "hello orbit", "hi orbit", "hay orbit",
        "okay orbit", "ok orbit", "hey siri", "hello siri", "hi siri",
        "okay siri", "ok siri", "siri", "orbit", "hello", "hi", "hey"
    ];

    private SpeechRecognitionEngine? _engine;
    private readonly SpeechSynthesizer _voice = new();
    private bool _awaitCommand;
    private DateTime _commandUntil;

    public event EventHandler? Woke;
    public event EventHandler<string>? Command;
    public event EventHandler<string>? Status;
    public event EventHandler? SpeakCompleted;
    public bool Available { get; private set; }
    public string StatusMessage { get; private set; } = "Starting…";

    public void Start()
    {
        try
        {
            var culture = CultureInfo.CurrentCulture;
            try { _engine = new SpeechRecognitionEngine(new CultureInfo("en-US")); }
            catch { _engine = new SpeechRecognitionEngine(culture); }

            var wake = new GrammarBuilder();
            wake.Append(new Choices(WakePhrases));
            _engine.LoadGrammar(new Grammar(wake) { Name = "wake" });
            _engine.LoadGrammar(new DictationGrammar { Name = "dictation" });
            _engine.SpeechRecognized += OnRecognized;
            _engine.SetInputToDefaultAudioDevice();
            _engine.RecognizeAsync(RecognizeMode.Multiple);
            _voice.SpeakCompleted += (_, _) => SpeakCompleted?.Invoke(this, EventArgs.Empty);
            Available = true;
            StatusMessage = "Listening for Hey Orbit";
            Status?.Invoke(this, StatusMessage);
            Log("voice-ready");
        }
        catch (Exception ex)
        {
            Available = false;
            StatusMessage = "Voice unavailable: " + ex.Message;
            Status?.Invoke(this, StatusMessage);
            Log("voice-error: " + ex.Message);
        }
    }

    public void BeginCommandListen()
    {
        _awaitCommand = true;
        _commandUntil = DateTime.UtcNow.AddSeconds(12);
        Status?.Invoke(this, "Listening…");
    }

    public void CancelListen() => _awaitCommand = false;

    public void StopSpeaking()
    {
        try { _voice.SpeakAsyncCancelAll(); } catch { }
    }

    public void Speak(string text)
    {
        try
        {
            _voice.SpeakAsyncCancelAll();
            if (string.IsNullOrWhiteSpace(text))
            {
                SpeakCompleted?.Invoke(this, EventArgs.Empty);
                return;
            }
            var t = text.Trim();
            var ellipsis = t.IndexOf('…');
            if (ellipsis > 8) t = t[..ellipsis].TrimEnd('.', ',');
            t = t.Replace("…", "").Trim();
            if (t.Length > 0)
                _voice.SpeakAsync(t);
            else
                SpeakCompleted?.Invoke(this, EventArgs.Empty);
        }
        catch
        {
            SpeakCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        var phrase = (e.Result.Text ?? "").Trim();
        if (phrase.Length == 0) return;

        var isWakeGrammar = e.Result.Grammar?.Name == "wake";
        var minConf = isWakeGrammar ? 0.08 : 0.28;
        if (e.Result.Confidence < minConf) return;

        Log($"heard '{phrase}' conf={e.Result.Confidence:F2} grammar={e.Result.Grammar?.Name}");

        var lower = phrase.ToLowerInvariant();
        if (TryParseWake(lower, out var wakeRest))
        {
            _awaitCommand = true;
            _commandUntil = DateTime.UtcNow.AddSeconds(12);
            Woke?.Invoke(this, EventArgs.Empty);
            if (wakeRest.Length > 0)
            {
                _awaitCommand = false;
                Command?.Invoke(this, wakeRest);
            }
            return;
        }

        if (_awaitCommand && DateTime.UtcNow < _commandUntil)
        {
            _awaitCommand = false;
            Command?.Invoke(this, phrase);
        }
    }

    private static bool TryParseWake(string lower, out string rest)
    {
        rest = "";
        lower = Regex.Replace(lower, @"[^\w\s']", "").Trim();

        foreach (var w in WakePhrases.OrderByDescending(x => x.Length))
        {
            if (lower == w)
            {
                if (w is "hello" or "hi" or "hey")
                    rest = w;
                return true;
            }
            if (lower.StartsWith(w + " ", StringComparison.Ordinal))
            {
                rest = lower[(w.Length + 1)..].Trim();
                return true;
            }
        }

        var fuzzy = Regex.Match(lower,
            @"^(hey|hello|hi|hay|okay|ok)\s+(orbit|siri)(?:\s+(?<cmd>.+))?$",
            RegexOptions.IgnoreCase);
        if (fuzzy.Success)
        {
            rest = fuzzy.Groups["cmd"].Success ? fuzzy.Groups["cmd"].Value.Trim() : "";
            return true;
        }

        if (lower is "hello" or "hi" or "hey")
        {
            rest = lower;
            return true;
        }

        return lower is "siri" or "orbit";
    }

    private static void Log(string line)
    {
        try
        {
            OrbitPaths.EnsureLayout();
            var path = Path.Combine(OrbitPaths.LogsDir, "voice.log");
            File.AppendAllText(path, $"{DateTime.Now:O} {line}{Environment.NewLine}");
        }
        catch { }
    }

    public void Dispose()
    {
        try { _engine?.RecognizeAsyncStop(); } catch { }
        _engine?.Dispose();
        _voice.Dispose();
    }
}
