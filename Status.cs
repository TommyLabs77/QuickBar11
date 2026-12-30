using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Automation;
using System.Windows.Input;

partial class Bar
{
    static Process guard;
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
    static void Win(byte key)
    {
        keybd_event(91, 0, 1, Z);
        keybd_event(key, 0, 0, Z);
        keybd_event(key, 0, 2, Z);
        keybd_event(91, 0, 3, Z);
    }
    TextBlock clock = new TextBlock(), day = new TextBlock(), date = new TextBlock();
    readonly UniformGrid labels = new UniformGrid { Rows = 3, Columns = 1 };
    readonly UniformGrid icons = new UniformGrid();
    readonly Dictionary<TrayHost.Item, Button> applications = new Dictionary<TrayHost.Item, Button>();
    readonly List<Button> system = new List<Button>();
    // Explorer also publishes legacy copies of Windows 11's quick-settings controls.
    static readonly HashSet<Guid> quickSettings = new HashSet<Guid> {
        new Guid("7820ae73-23e3-4229-82c1-e41cb67d5b9c"), // Volume
        new Guid("7820ae74-23e3-4229-82c1-e41cb67d5b9c"), // Network
        new Guid("7820ae75-23e3-4229-82c1-e41cb67d5b9c")  // Power
    };

    static void UpdateTray()
    {
        if (guard.HasExited)
        {
            app.Shutdown();
            return;
        }
        Shell.Hide();
        TrayHost.Refresh();
        SystemTray.Poll(app.Dispatcher);
        if (TrayHost.Changed)
        {
            TrayHost.Changed = false;
            foreach (var bar in bars)
                bar.RefreshTray();
        }
    }

    void FitTray(int inner)
    {
        int count = icons.Children.Count;
        icons.Rows = Math.Max(1, Math.Min(count, inner / 22));
        icons.Columns = Math.Max(1, (count + icons.Rows - 1) / icons.Rows);
        icons.Height = icons.Rows * 22;
        icons.Width = icons.Columns * 24;
    }

    static TextBlock Glyph(string glyph)
    {
        return new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe Fluent Icons"),
                               FontSize = 16, Foreground = Paint("#CDEAFF"),
                               HorizontalAlignment = HorizontalAlignment.Center };
    }

    static void Describe(Button button, string text)
    {
        button.ToolTip = text;
        AutomationProperties.SetName(button, text);
    }

    static void RightClick(Button button, Action action)
    {
        button.PreviewMouseRightButtonUp += (o, e) =>
        {
            e.Handled = true;
            action();
        };
        button.ContextMenuOpening += (o, e) => e.Handled = true;
    }

    Button ApplicationIcon(TrayHost.Item item)
    {
        var image = new Image { Width = 16, Height = 16 };
        // Physical presses are handled below. Keep Invoke available to UI Automation.
        var button = Btn(image, "", () => { item.Notify(0x201); item.Notify(0x202); });
        button.ContextMenuOpening += (o, e) => e.Handled = true;
        button.PreviewMouseDown += (o, e) =>
        {
            int code = e.ChangedButton == MouseButton.Left ? 0x201 :
                       e.ChangedButton == MouseButton.Right ? 0x204 : 0x207;
            item.Notify(code + (e.ClickCount == 2 ? 2 : 0));
            button.CaptureMouse();
            e.Handled = true;
        };
        button.PreviewMouseUp += (o, e) =>
        {
            button.ReleaseMouseCapture();
            item.Notify(e.ChangedButton == MouseButton.Left ? 0x202 :
                        e.ChangedButton == MouseButton.Right ? 0x205 : 0x208);
            e.Handled = true;
        };
        button.MouseMove += (o, e) => item.Notify(0x200);
        button.MouseEnter += (o, e) => { if (item.version >= 4) item.Notify(0x406); };
        button.MouseLeave += (o, e) => { if (item.version >= 4) item.Notify(0x407); };
        return button;
    }

    void UpdateIconBounds(object sender, EventArgs e)
    {
        // LayoutUpdated also fires while controls are being removed. IsLoaded
        // stays true until WPF dispatches Unloaded, after the visual disconnects.
        if (retiring || PresentationSource.FromVisual(icons) == null)
            return;
        foreach (var pair in applications)
        {
            var button = pair.Value;
            if (button.Parent != icons || !button.IsArrangeValid)
                continue;
            var p = button.PointToScreen(new Point());
            var q = button.PointToScreen(new Point(button.ActualWidth, button.ActualHeight));
            pair.Key.bounds = new System.Drawing.Rectangle((int)p.X, (int)p.Y, (int)(q.X - p.X), (int)(q.Y - p.Y));
        }
    }

    void RefreshTray()
    {
        var order = new List<Button>();
        foreach (var item in TrayHost.Items)
        {
            if (item.image == null || item.inactive || quickSettings.Contains(item.guid))
                continue;
            Button button;
            if (!applications.TryGetValue(item, out button))
                applications[item] = button = ApplicationIcon(item);
            ((Image)button.Content).Source = item.image;
            string name = item.tip;
            if (String.IsNullOrEmpty(name))
            {
                try { using (var process = Process.GetProcessById(item.pid)) name = process.ProcessName; }
                catch (ArgumentException) { continue; }
                catch (InvalidOperationException) { continue; }
                catch (System.ComponentModel.Win32Exception) { name = item.pid.ToString(); }
            }
            Describe(button, name);
            order.Add(button);
        }
        foreach (var gone in applications.Keys.Where(i => !TrayHost.Items.Contains(i)).ToArray())
            applications.Remove(gone);

        var controls = SystemTray.Current.icons.Where(control => !control.notification ||
            !applications.Any(pair => order.Contains(pair.Value) && pair.Key.tip == control.name)).ToList();
        while (system.Count > controls.Count)
            system.RemoveAt(system.Count - 1);
        for (int i = 0; i < controls.Count; i++)
        {
            if (i == system.Count)
            {
                Button b = null;
                b = Btn(null, "", () => ((SystemTray.Control)b.Tag).Invoke(false));
                RightClick(b, () => ((SystemTray.Control)b.Tag).Invoke(true));
                system.Add(b);
            }
            var control = controls[i];
            var button = system[i];
            button.Tag = control;
            Describe(button, control.name);
            button.Content = control.image == null ? (object)Glyph(control.glyph)
                : new Image { Source = control.image, Width = 16, Height = 16 };
            order.Add(button);
        }
        if (controls.Count == 0)
        {
            order.Add(Btn(Glyph("\uE767"), T("Sound"), () => Win(65)));
            order.Add(Btn(Glyph("\uE774"), T("Network"), () => Run("ms-settings:network-status")));
        }
        order.Add(bluetooth);
        order.Add(settings);
        if (!order.SequenceEqual(icons.Children.Cast<Button>()))
        {
            icons.Children.Clear();
            foreach (var button in order)
                icons.Children.Add(button);
            FitTray((taskRows + 1) * c.RowHeight);
        }
    }

    Button bluetooth, settings;

    void TimeNow()
    {
        var now = DateTime.Now;
        clock.Text = now.ToString("HH:mm", displayCulture);
        day.Text = now.ToString("dddd", displayCulture);
        date.Text = now.ToString(T("DateFormat"), displayCulture);
    }
    void Status(DockPanel root)
    {
        var status = new DockPanel { Margin = new Thickness(3, 0, 0, 0) };
        DockPanel.SetDock(status, Dock.Right);
        root.Children.Add(status);
        status.Children.Add(
            new Border { Width = 1, Background = Paint("#384152"), Margin = new Thickness(0, 5, 3, 5) });
        var box = new Viewbox { Child = icons, StretchDirection = StretchDirection.DownOnly,
                                VerticalAlignment = VerticalAlignment.Center };
        status.Children.Add(box);
        if (screen.Primary)
            icons.LayoutUpdated += UpdateIconBounds;
        root.SizeChanged += delegate
        {
            box.MaxWidth = Math.Max(1, root.ActualWidth - MinAreaWidth - 180);
        };
        bluetooth = Btn(Glyph("\uE702"), T("Bluetooth"), () => Run("ms-settings:bluetooth"));
        settings = Btn(Glyph("\uE713"), T("Settings"), Settings);
        Describe(bluetooth, T("Bluetooth"));
        Describe(settings, T("Settings"));
        foreach (var t in new[] { clock, day, date })
        {
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Foreground = t == clock ? Brushes.White : Paint("#CEE1F4");
            t.FontSize = t == clock ? 16 : 12;
            labels.Children.Add(t);
        }
        clock.FontWeight = FontWeights.SemiBold;
        var calendar = Btn(labels, T("Calendar"), () => Win(78));
        Describe(calendar, T("Calendar"));
        calendar.Width = 84;
        RightClick(calendar, () => {
            if (SystemTray.Current.clock != null)
                SystemTray.Current.clock.Invoke(true);
        });
        status.Children.Add(calendar);
        var notifications = Btn(Glyph("\uEA8F"), T("Notifications"), () => Win(78));
        notifications.Width = 30;
        Describe(notifications, T("Notifications"));
        RightClick(notifications, () => Run("ms-settings:notifications"));
        status.Children.Add(notifications);
        TimeNow();
        RefreshTray();
    }
}
