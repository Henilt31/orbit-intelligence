using Orbit.Core;
using Orbit.Windows;

namespace Orbit.Shell.Windows;

public partial class SettingsWindow : System.Windows.Window
{
    public SettingsWindow(OrbitSession session)
    {
        InitializeComponent();
        Body.Text =
            "General — Orbit Intelligence is a local Windows assistant.\n" +
            "Appearance — Translucent overlay, original Orbit symbol (not a Siri replica).\n" +
            "Voice — Optional. Not required. Local-first; not enabled in this slice.\n" +
            "Microphone / Wake Word — Hey Orbit. Disabled until after the text slice.\n" +
            "Models — Deterministic router now. Local ONNX later. No cloud API required.\n" +
            $"Privacy — Data lives in {OrbitPaths.Root}. Friday is never touched.\n" +
            "Memory — Working / conversation / long-term are separate. Long-term is editable files.\n" +
            "Indexing — Desktop, Documents, Downloads, Pictures, Videos, Start Menu shortcuts.\n" +
            "Applications — Notepad, Explorer, Terminal, Cursor, VS Code, Chrome, Edge, Spotify, Settings.\n" +
            "Permissions — Safe auto-runs. Sensitive and destructive ask first. Critical never auto-runs.\n" +
            "Capabilities — Registered executors only. The model cannot shell out.\n" +
            "Automation — One-shot vs scheduled. Scheduler is designed, not yet armed.\n" +
            "Performance — Overlay animation is independent of capability execution.\n" +
            "Diagnostics — Request traces in logs/requests.jsonl (no prompt body in privacy mode).\n\n" +
            "Shortcuts\n" +
            "  Ctrl+Alt+Space     Assistant overlay\n" +
            "  Ctrl+Shift+Space   Orbit Search (Spotlight-style)\n" +
            "  Win+Shift+O        Visual ask (on-demand capture path)";
    }
}
