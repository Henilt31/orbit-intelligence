using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Key = System.Windows.Input.Key;
using MouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;
using Orbit.Core.Index;
using Orbit.Windows;
using Orbit.Windows.Native;

namespace Orbit.Shell.Windows;

public partial class SpotlightWindow : System.Windows.Window
{
    private readonly OrbitSession _session;

    public SpotlightWindow(OrbitSession session)
    {
        InitializeComponent();
        _session = session;
        Loaded += (_, _) => Center();
        Deactivated += (_, _) => Hide();
    }

    public void Reveal()
    {
        Center();
        Show();
        Activate();
        Topmost = true;
        var hwnd = new WindowInteropHelper(this).Handle;
        Win32.PinTopmost(hwnd);
        QueryBox.Focus();
        QueryBox.SelectAll();
        Refresh(QueryBox.Text);
    }

    private void Center()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2 - 40;
    }

    private void QueryBox_OnTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        => Refresh(QueryBox.Text);

    private void QueryBox_OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Hide(); return; }
        if (e.Key == Key.Down)
        {
            Results.Focus();
            if (Results.Items.Count > 0) Results.SelectedIndex = 0;
            e.Handled = true;
        }
        if (e.Key == Key.Enter)
        {
            LaunchSelected();
            e.Handled = true;
        }
    }

    private void Results_OnMouseDoubleClick(object sender, MouseButtonEventArgs e) => LaunchSelected();

    private void Refresh(string query)
    {
        Results.ItemsSource = _session.Index.Search(query, 10);
        if (Results.Items.Count > 0) Results.SelectedIndex = 0;
    }

    private void LaunchSelected()
    {
        if (Results.SelectedItem is not SpotlightHit hit)
        {
            var q = QueryBox.Text.Trim();
            if (q.Length > 0)
                _ = _session.Orchestrator.HandleAsync(new Orbit.Core.OrbitRequest { Text = "open " + q });
            Hide();
            return;
        }
        try
        {
            if (hit.Kind == "launcher")
            {
                _ = _session.Orchestrator.HandleAsync(new Orbit.Core.OrbitRequest { Text = "open " + hit.Title });
            }
            else
            {
                Process.Start(new ProcessStartInfo(hit.Path) { UseShellExecute = true });
            }
        }
        catch { }
        Hide();
    }
}
