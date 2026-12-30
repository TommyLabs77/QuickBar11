using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Reflection;
using System.Globalization;

partial class Bar
{
    static Process guard;
    static DateTime until;
    static bool open;
    static int trayWidth;
    static void Protect()
    {
        Directory.CreateDirectory(dir);
        string exe = Path.Combine(dir, "QuickBarRestore.exe");
        using (var input = Assembly.GetExecutingAssembly().GetManifestResourceStream("restore")) using (
            var output = File.Create(exe)) input.CopyTo(output);
        string name = @"Local\QuickBar11." + Guid.NewGuid();
        using (var ready = new EventWaitHandle(false, EventResetMode.ManualReset, name))
        {
            guard = Process.Start(new ProcessStartInfo(exe, ownPid + " " + name) { UseShellExecute = false,
                                                                                   CreateNoWindow = true });
            if (!ready.WaitOne(4000))
                throw new UserError(T("GuardFailed"));
        }
    }
    static void UpdateTray(bool force)
    {
        if (guard.HasExited)
        {
            Shell.Restore();
            app.Shutdown();
            return;
        }
        bool visible = DateTime.UtcNow < until;
        force |= visible != open;
        open = visible;
        int w = Shell.Sync(c.ShowTray, open, force);
        if (w != trayWidth || force)
        {
            trayWidth = w;
            foreach (var bar in bars)
            {
                bar.status.Margin =
                    new Thickness(3, 0, bar.screen.Primary ? Math.Ceiling(w / bar.scale) : 0, 0);
                bar.Place();
            }
        }
    }
    static void ToggleTray()
    {
        until = open ? DateTime.MinValue : DateTime.UtcNow.AddSeconds(20);
        UpdateTray(true);
    }
    static void Win(byte key)
    {
        keybd_event(91, 0, 1, Z);
        keybd_event(key, 0, 0, Z);
        keybd_event(key, 0, 2, Z);
        keybd_event(91, 0, 3, Z);
    }
    TextBlock clock = new TextBlock(), day = new TextBlock(), date = new TextBlock();
    DockPanel status = new DockPanel { Width = 153, MaxHeight = 84 };
    readonly UniformGrid labels = new UniformGrid { Rows = 3, Columns = 1 };
    void TimeNow()
    {
        var now = DateTime.Now;
        clock.Text = now.ToString("HH:mm", displayCulture);
        day.Text = now.ToString("dddd", displayCulture);
        date.Text = now.ToString(T("DateFormat"), displayCulture);
    }
    void Status(DockPanel root)
    {
        DockPanel.SetDock(status, Dock.Right);
        root.Children.Add(status);
        status.Children.Add(
            new Border { Width = 1, Background = Paint("#384152"), Margin = new Thickness(0, 5, 3, 5) });
        var icons = new UniformGrid { Rows = 3, Columns = 2, Width = 62 };
        status.Children.Add(icons);
        Action<string, string, Action> icon = (glyph, tip, act) => icons.Children.Add(Btn(
            new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe Fluent Icons"), FontSize = 16,
                            Foreground = Paint("#CDEAFF"), HorizontalAlignment = HorizontalAlignment.Center },
            tip, act));
        icon("\uE767", T("Sound"), () => Win(65));
        icon("\uE774", T("Network"), () => Run("ms-settings:network-status"));
        icon("\uE702", T("Bluetooth"), () => Run("ms-settings:bluetooth"));
        icon("\uEA8F", T("Notifications"), () => Win(78));
        icon("\uE70E", T("ToggleTray"), ToggleTray);
        icon("\uE713", T("Settings"), Settings);
        foreach (var t in new[] { clock, day, date })
        {
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Foreground = t == clock ? Brushes.White : Paint("#CEE1F4");
            t.FontSize = t == clock ? 16 : 12;
            labels.Children.Add(t);
        }
        clock.FontWeight = FontWeights.SemiBold;
        status.Children.Add(Btn(labels, T("Calendar"), () => Win(78)));
        TimeNow();
    }
}
