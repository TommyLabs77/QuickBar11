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

    void FitTray(int inner, List<Button> buttons = null)
    {
        if (buttons == null)
            buttons = icons.Children.OfType<Button>().ToList();
        int count = buttons.Count;
        icons.Rows = Math.Max(1, Math.Min(count, inner / 22));
        icons.Columns = Math.Max(1, (count + icons.Rows - 1) / icons.Rows);
        icons.Height = icons.Rows * 22;
        icons.Width = icons.Columns * 24;

        // Only honour manually created gaps when they fit in the compact grid.
        int spare = icons.Rows * icons.Columns - count;
        var cells = new List<UIElement>();
        foreach (string key in c.TrayOrder)
        {
            if (String.IsNullOrEmpty(key))
            {
                if (spare > 0)
                {
                    var gap = cells.Count < icons.Children.Count ? icons.Children[cells.Count] as Border : null;
                    cells.Add(gap ?? new Border { IsHitTestVisible = false });
                    spare--;
                }
                continue;
            }
            int index = buttons.FindIndex(b => b.Uid == key);
            if (index < 0)
                continue;
            cells.Add(buttons[index]);
            buttons.RemoveAt(index);
        }
        cells.AddRange(buttons);
        if (cells.SequenceEqual(icons.Children.Cast<UIElement>()))
            return;
        icons.Children.Clear();
        foreach (var cell in cells)
            icons.Children.Add(cell);
    }

    void MoveTrayIcon(Button button, Point point)
    {
        if (point.X < 0 || point.Y < 0 || point.X >= icons.ActualWidth || point.Y >= icons.ActualHeight)
            return;
        int from = icons.Children.IndexOf(button);
        int to = (int)(point.Y * icons.Rows / icons.ActualHeight) * icons.Columns +
                 (int)(point.X * icons.Columns / icons.ActualWidth);
        if (from < 0 || from == to)
            return;
        var keys = icons.Children.Cast<UIElement>().Select(cell => cell.Uid).ToList();
        while (keys.Count <= to)
            keys.Add("");
        keys[from] = keys[to];
        keys[to] = button.Uid;
        // Keep places for apps that are temporarily closed.
        for (int i = 0; i < c.TrayOrder.Count; i++)
        {
            string key = c.TrayOrder[i];
            if (!String.IsNullOrEmpty(key) && !keys.Contains(key))
                keys.Insert(Math.Min(i, keys.Count), key);
        }
        while (keys.Count > 0 && String.IsNullOrEmpty(keys.Last()))
            keys.RemoveAt(keys.Count - 1);
        c.TrayOrder = keys;
        Save();
        foreach (var bar in bars)
            bar.RefreshTray();
    }

    Button TrayButton(object content, string tip, Action click)
    {
        var button = Btn(content, tip, click);
        Point down = new Point();
        bool dragging = false;
        button.PreviewMouseLeftButtonDown += (o, e) => down = e.GetPosition(icons);
        Action<Point> move = point =>
        {
            if (!button.IsMouseCaptured)
                return;
            var offset = point - down;
            if (!dragging && Math.Abs(offset.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(offset.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            dragging = true;
            Panel.SetZIndex(button, 1);
            button.Opacity = 0.8;
            button.RenderTransform = new TranslateTransform(offset.X, offset.Y);
        };
        button.PreviewMouseMove += (o, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                move(e.GetPosition(icons));
        };
        button.PreviewMouseLeftButtonUp += (o, e) =>
        {
            var point = e.GetPosition(icons);
            move(point);
            if (!dragging)
                return;
            e.Handled = true;
            button.ReleaseMouseCapture();
            MoveTrayIcon(button, point);
        };
        button.LostMouseCapture += delegate
        {
            dragging = false;
            Panel.SetZIndex(button, 0);
            button.Opacity = 1;
            button.RenderTransform = Transform.Identity;
        };
        return button;
    }

    // The four drawings use a common 16 DIP canvas. Keep the full canvas when
    // scaling so the narrow Bluetooth rune stays centered at every display DPI.
    static DrawingImage TrayDrawing(Action<DrawingContext> draw)
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new System.Windows.Rect(0, 0, 16, 16));
            draw(dc);
        }
        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

    static Pen IconStroke(Brush color, double width)
    {
        return new Pen(color, width) { StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
    }

    const string BluetoothGlyph = "\uE702";
    static readonly Dictionary<string, DrawingImage> statusImages = StatusImages();
    static Dictionary<string, DrawingImage> StatusImages()
    {
        var ice = Paint("#D6EDFF");
        var blue = Paint("#62CFFF");
        return new Dictionary<string, DrawingImage> {
            // Network monitor and Ethernet plug
            { "\uE774", TrayDrawing(dc => {
                dc.DrawGeometry(null, IconStroke(ice, 1.5), Geometry.Parse(
                    "M14.25,5 V3 Q14.25,1.75 13,1.75 H2.5 Q1.25,1.75 1.25,3 V10 " +
                    "Q1.25,11.25 2.5,11.25 H7.5 M6,11.25 V14.25 M3.5,14.25 H8.5"));
                dc.DrawGeometry(blue, null, Geometry.Parse(
                    "M9,7 H16 V12 H14.5 V13.25 H13.5 V16 H11.5 V13.25 H10.5 V12 H9 Z " +
                    "M10,8 H11 V10 H10 Z M12,8 H13 V10 H12 Z M14,8 H15 V10 H14 Z"));
            }) },
            { BluetoothGlyph, TrayDrawing(dc => {
                var navy = new LinearGradientBrush(Color.FromRgb(0, 88, 205), Color.FromRgb(0, 47, 148), 90);
                dc.DrawRoundedRectangle(navy, null, new System.Windows.Rect(2, 0, 12, 16), 6, 6);
                dc.DrawGeometry(null, IconStroke(Brushes.White, 1.35), Geometry.Parse(
                    "M4.9,4.9 L11.1,10.9 L7.6,13.7 V2.3 L11.1,5.1 L4.9,11.1"));
            }) },
            // Speaker with two sound waves
            { "\uE767", TrayDrawing(dc => {
                dc.DrawGeometry(ice, null, Geometry.Parse(
                    "M1,5 H3.5 L7,2.25 Q8,1.6 8,3 V13 Q8,14.4 7,13.75 L3.5,11 H1 Q0.5,11 0.5,10.5 V5.5 Q0.5,5 1,5 Z"));
                dc.DrawGeometry(null, IconStroke(blue, 1.6), Geometry.Parse(
                    "M10.5,5.5 Q12.6,8 10.5,10.5 M13,3.25 Q17.25,8 13,12.75"));
            }) },
            // Gear and hub
            { "\uE713", TrayDrawing(dc => {
                dc.DrawGeometry(ice, null, Geometry.Parse(
                    "M6.8,0.5 H9.2 L9.7,2.4 L10.9,2.9 L12.6,2 L14,3.4 L13.1,5.1 L13.6,6.3 " +
                    "L15.5,6.8 V9.2 L13.6,9.7 L13.1,10.9 L14,12.6 L12.6,14 L10.9,13.1 L9.7,13.6 " +
                    "L9.2,15.5 H6.8 L6.3,13.6 L5.1,13.1 L3.4,14 L2,12.6 L2.9,10.9 L2.4,9.7 " +
                    "L0.5,9.2 V6.8 L2.4,6.3 L2.9,5.1 L2,3.4 L3.4,2 L5.1,2.9 L6.3,2.4 Z " +
                    "M4.5,8 A3.5,3.5 0 1 0 11.5,8 A3.5,3.5 0 1 0 4.5,8 Z"));
                dc.DrawEllipse(blue, null, new Point(8, 8), 1.8, 1.8);
            }) }
        };
    }

    static FrameworkElement Glyph(string glyph)
    {
        DrawingImage source;
        if (statusImages.TryGetValue(glyph, out source) && source != null)
            return new Image { Source = source, Width = 16, Height = 16, SnapsToDevicePixels = true,
                               HorizontalAlignment = HorizontalAlignment.Center };
        if (glyph == "NV")
            return new TextBlock { Text = glyph, FontSize = 11, FontWeight = FontWeights.SemiBold,
                                   Foreground = Paint("#92CD30"), HorizontalAlignment = HorizontalAlignment.Center };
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
        // Defer the left press until WPF confirms a click. A drag must never launch the app.
        int left = 0x201;
        var button = TrayButton(image, "", () => { item.Notify(left); item.Notify(0x202); left = 0x201; });
        button.ContextMenuOpening += (o, e) => e.Handled = true;
        button.PreviewMouseDown += (o, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                left = e.ClickCount == 2 ? 0x203 : 0x201;
                return;
            }
            int code = e.ChangedButton == MouseButton.Right ? 0x204 : 0x207;
            item.Notify(code + (e.ClickCount == 2 ? 2 : 0));
            button.CaptureMouse();
            e.Handled = true;
        };
        button.PreviewMouseUp += (o, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
                return;
            button.ReleaseMouseCapture();
            item.Notify(e.ChangedButton == MouseButton.Right ? 0x205 : 0x208);
            e.Handled = true;
        };
        button.MouseMove += (o, e) => { if (!button.IsMouseCaptured) item.Notify(0x200); };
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
        // Do not recycle a live button under the pointer during a drag.
        var captured = Mouse.Captured as Button;
        if (captured != null && captured.Parent == icons)
        {
            TrayHost.Changed = true;
            return;
        }
        var order = new List<Button>();
        bool hasBluetooth = false;
        var security = SystemTray.Current.icons.Find(control => control.security);
        Button shield = null;
        int shieldPriority = 0;
        foreach (var item in TrayHost.Items)
        {
            bool isBluetooth = SystemTray.IsBluetooth(item.tip);
            if (item.inactive || quickSettings.Contains(item.guid) ||
                (isBluetooth ? hasBluetooth || item.message == 0 : item.image == null))
                continue;
            string name = item.tip;
            bool securityId = item.guid == SystemTray.WindowsSecurity;
            if (String.IsNullOrEmpty(name) && !securityId)
            {
                try { using (var process = Process.GetProcessById(item.pid)) name = process.ProcessName; }
                catch (ArgumentException) { continue; }
                catch (InvalidOperationException) { continue; }
                catch (System.ComponentModel.Win32Exception) { name = item.pid.ToString(); }
            }
            bool isShield = securityId || SystemTray.IsWindowsSecurity(name);
            if (isShield)
            {
                // During startup the same shield can have a process name, a localized
                // tooltip and a separate Explorer button. Keep one live click target.
                bool hasTip = !String.IsNullOrWhiteSpace(name) && !SystemTray.IsSecurityProcessName(name);
                int priority = (item.message != 0 ? 4 : 0) + (hasTip ? 2 : 0) + (securityId ? 1 : 0);
                if ((shield != null && priority <= shieldPriority) || (security != null && item.message == 0))
                    continue;
                if (shield != null)
                    order.Remove(shield);
                shieldPriority = priority;
                if (!hasTip)
                    name = security != null && !SystemTray.IsSecurityProcessName(security.name)
                        ? security.name : T("WindowsSecurity");
            }
            Button button;
            if (!applications.TryGetValue(item, out button))
                applications[item] = button = ApplicationIcon(item);
            if (isShield)
                shield = button;
            if (isBluetooth)
                hasBluetooth = true;
            button.Uid = isBluetooth ? "bluetooth" : isShield ? "security" : item.OrderKey;
            ((Image)button.Content).Source = isBluetooth ? (ImageSource)statusImages[BluetoothGlyph] : item.image;
            Describe(button, name);
            order.Add(button);
        }
        foreach (var gone in applications.Keys.Where(i => !TrayHost.Items.Contains(i)).ToArray())
            applications.Remove(gone);

        // Prefer the application's full mouse callbacks, then Explorer's menu.
        // The settings shortcut is only needed when Windows exposes neither.
        var controls = new List<SystemTray.Control>();
        foreach (var control in SystemTray.Current.icons)
        {
            if (control.bluetooth)
            {
                if (hasBluetooth)
                    continue;
                hasBluetooth = true;
            }
            else if (control.security ? shield != null :
                     control.notification && applications.Any(pair => order.Contains(pair.Value) &&
                         pair.Key.tip == control.name))
                continue;
            controls.Add(control);
        }
        while (system.Count > controls.Count)
            system.RemoveAt(system.Count - 1);
        for (int i = 0; i < controls.Count; i++)
        {
            if (i == system.Count)
            {
                Button b = null;
                b = TrayButton(null, "", () => ((SystemTray.Control)b.Tag).Invoke(false));
                RightClick(b, () => ((SystemTray.Control)b.Tag).Invoke(true));
                system.Add(b);
            }
            var control = controls[i];
            var button = system[i];
            button.Tag = control;
            button.Uid = control.bluetooth ? "bluetooth" : control.security ? "security" :
                         control.key ?? "system:" + control.glyph;
            Describe(button, control.security && SystemTray.IsSecurityProcessName(control.name)
                ? T("WindowsSecurity") : control.name);
            button.Content = control.image == null ? (object)Glyph(control.glyph)
                : new Image { Source = control.image, Width = 16, Height = 16 };
            order.Add(button);
        }
        if (controls.Count == 0)
        {
            order.Add(sound);
            order.Add(network);
        }
        if (!hasBluetooth)
            order.Add(bluetooth);
        order.Add(settings);
        // Multiple instances may publish the same numeric ID or system glyph.
        var used = new HashSet<string>();
        foreach (var button in order)
        {
            string key = button.Uid;
            for (int n = 2; !used.Add(button.Uid); n++)
                button.Uid = key + "#" + n;
        }
        FitTray((taskRows + 1) * c.RowHeight, order);
    }

    Button bluetooth, settings, sound, network;

    void TimeNow()
    {
        var now = DateTime.Now;
        clock.Text = now.ToString("HH:mm", displayCulture);
        day.Text = now.ToString("dddd", displayCulture);
        date.Text = now.ToString(T("DateFormat"), displayCulture);
    }
    void Status(DockPanel root)
    {
        var status = new DockPanel { Margin = new Thickness(7, 0, 0, 0) };
        DockPanel.SetDock(status, Dock.Right);
        root.Children.Add(status);
        var box = new Viewbox { Child = icons, StretchDirection = StretchDirection.DownOnly,
                                VerticalAlignment = VerticalAlignment.Center };
        status.Children.Add(box);
        if (screen.Primary)
            icons.LayoutUpdated += UpdateIconBounds;
        root.SizeChanged += delegate
        {
            box.MaxWidth = Math.Max(1, root.ActualWidth - MinAreaWidth - 180);
        };
        sound = TrayButton(Glyph("\uE767"), T("Sound"), () => Win(65));
        sound.Uid = "system:\uE767";
        network = TrayButton(Glyph("\uE774"), T("Network"), () => Run("ms-settings:network-status"));
        network.Uid = "system:\uE774";
        bluetooth = TrayButton(Glyph(BluetoothGlyph), T("Bluetooth"), () => Run("ms-settings:bluetooth"));
        bluetooth.Uid = "bluetooth";
        settings = TrayButton(Glyph("\uE713"), T("Settings"), Settings);
        settings.Uid = "settings";
        Describe(bluetooth, T("Bluetooth"));
        Describe(settings, T("Settings"));
        foreach (var t in new[] { clock, day, date })
        {
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.VerticalAlignment = VerticalAlignment.Center;
            t.Foreground = Paint("#CEE1F4");
            t.FontSize = 12;
            labels.Children.Add(t);
        }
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
