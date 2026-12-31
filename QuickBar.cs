using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Automation;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using H = System.IntPtr;

public partial class Config
{
    public string Language = "auto";
    public int Height = 90, Size = 16, Alpha = 97;
    public AreaPlacement WindowsArea = new AreaPlacement(), ShortcutsArea = new AreaPlacement();
    public bool ShortcutsOnTop;
    public string Color = "#161C27";
    public int LayoutVersion;
    public bool Locked, Progress = true;
    public string MenuTheme = "auto";
    public List<string> Links = new List<string>();
    public List<string> TrayOrder = new List<string>();
    public bool ShouldSerializeTrayOrder() { return TrayOrder.Count != 0; }
}
partial class Bar : Window
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int l, t, r, b;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct AB
    {
        public int size;
        public H hwnd;
        public uint msg, edge;
        public Rect rect;
        public H param;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public H icon;
        public int index, attr;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string type;
    }
    delegate bool Visit(H h, H p);
    [DllImport("shell32", EntryPoint = "SHAppBarMessage")]
    static extern H NativeAppBarMessage(int m, ref AB a);
    [DllImport("shell32", CharSet = CharSet.Unicode)]
    static extern H SHGetFileInfo(string path, int attr, out Info i, int size, int flags);
    [DllImport("user32")]
    static extern bool EnumWindows(Visit v, H p);
    [DllImport("user32")]
    static extern bool IsWindowVisible(H h);
    [DllImport("user32")]
    static extern bool IsIconic(H h);
    [DllImport("user32")]
    static extern H GetForegroundWindow();
    [DllImport("user32")]
    static extern bool SetForegroundWindow(H h);
    [DllImport("user32")]
    static extern bool ShowWindowAsync(H h, int cmd);
    [DllImport("user32")]
    static extern bool PostMessage(H h, int m, H w, H l);
    [DllImport("user32")]
    static extern int GetWindowLong(H h, int i);
    [DllImport("user32")]
    static extern H GetWindow(H h, int i);
    [DllImport("user32")]
    static extern bool GetWindowRect(H h, out Rect r);
    [DllImport("user32")]
    static extern bool SetWindowPos(H h, H z, int x, int y, int w, int height, int flags);
    [DllImport("user32", CharSet = CharSet.Unicode)]
    static extern int GetWindowText(H h, StringBuilder b, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)]
    static extern int GetClassName(H h, StringBuilder b, int n);
    [DllImport("user32")]
    static extern uint GetWindowThreadProcessId(H h, out int pid);
    [DllImport("user32")]
    static extern H SendMessageTimeout(H h, int m, H w, H l, int flags, int timeout, out H result);
    [DllImport("user32", EntryPoint = "GetClassLongPtrW")]
    static extern H ClassIcon(H h, int i);
    [DllImport("user32")]
    static extern bool DestroyIcon(H h);
    [DllImport("user32")]
    static extern void keybd_event(byte key, byte scan, int flags, H extra);
    [DllImport("dwmapi")]
    static extern int DwmGetWindowAttribute(H h, int key, out int val, int len);
    static readonly H Z = H.Zero;
    static int ownPid = Process.GetCurrentProcess().Id;
    static Config c = new Config();
    static string dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuickBar11");
    static string file = Path.Combine(dir, "settings.xml");
    static System.Xml.Serialization.XmlSerializer xml =
        new System.Xml.Serialization.XmlSerializer(typeof(Config));
    static List<Bar> bars = new List<Bar>();
    static Window prefs;
    static Application app;
    static DispatcherTimer timer = new DispatcherTimer();
    static void Save()
    {
        try
        {
            Directory.CreateDirectory(dir);
            using (var s = File.Create(file + ".tmp")) xml.Serialize(s, c);
            if (File.Exists(file))
                File.Replace(file + ".tmp", file, null);
            else
                File.Move(file + ".tmp", file);
        }
        catch (Exception e)
        {
            Error(e, T("SettingsSave") + "\n" + file);
        }
    }
    [STAThread]
    static void Main(string[] args)
    {
        bool prepare = args.Contains("--prepare");
        ApplyLanguage();
        bool first;
        using (var mutex = new System.Threading.Mutex(true, "Local\\QuickBar11.Single", out first))
        {
            if (!first)
                return;
            bool existing = File.Exists(file);
            if (existing)
            {
                try
                {
                    using (var s = File.OpenRead(file)) c = (Config)xml.Deserialize(s);
                    ApplyLanguage();
                }
                catch (Exception e)
                {
                    Error(e, T("SettingsRead") + "\n" + file);
                    return;
                }
            }
            try
            {
                EnsureFolder();
            }
            catch (Exception e)
            {
                Error(e, T("FolderFailed") + "\n" + folder);
                return;
            }
            if (!existing && !Directory.GetFiles(folder).Any(IsShortcut))
                foreach (string x in new[] { "explorer.exe", "notepad.exe", "calc.exe", "cmd.exe" })
                {
                    var p = Path.Combine(Environment.GetFolderPath(x == "explorer.exe"
                                                                       ? Environment.SpecialFolder.Windows
                                                                       : Environment.SpecialFolder.System),
                                         x);
                    if (File.Exists(p))
                        c.Links.Add(p);
                }
            if (c.LayoutVersion == 0)
            {
                if (c.Height == 111)
                    c.Height = 90;
                if (c.Size == 22)
                    c.Size = 16;
            }
            c.InitializeRows();
            try
            {
                if (!prepare)
                    WatchFolder();
                MigrateLinks();
                if (prepare)
                {
                    using (var key = Registry.CurrentUser.OpenSubKey(
                               runKey, true)) if (key != null && key.GetValue("QuickBar11") != null)
                        key.SetValue("QuickBar11", "\"" + Forms.Application.ExecutablePath + "\"");
                    return;
                }
                Protect();
            }
            catch (Exception e)
            {
                Error(e);
                return;
            }
            app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            SystemEvents.DisplaySettingsChanged += delegate
            {
                app.Dispatcher.BeginInvoke(new Action(Rebuild));
            };
            timer.Interval = TimeSpan.FromMilliseconds(600);
            timer.Tick += delegate
            {
                CheckFolder();
                if (DisplaySettingsChanged())
                    Rebuild();
                else
                {
                    UpdateTray();
                    RefreshWindows();
                }
            };
            try
            {
                Rebuild();
                // Initial ABN_POSCHANGED messages can arrive after Show. Let
                // Explorer finish sizing the AppBars before requesting icons.
                app.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(delegate {
                    TrayHost.Start();
                    UpdateTray();
                }));
                ObserveStart();
                ObserveTasks();
                timer.Start();
                app.Run();
            }
            finally
            {
                StopObservingTasks();
                TrayHost.Stop();
                if (watcher != null)
                    watcher.Dispose();
                Shell.Restore();
            }
        }
    }
    static void Rebuild()
    {
        foreach (var b in bars)
        {
            b.retiring = true;
            b.Close();
        }
        bars.Clear();
        displays = ReadDisplays();
        foreach (var s in Forms.Screen.AllScreens.Where(s => displays.Targets.Contains(s.DeviceName)))
        {
            var b = new Bar(s);
            bars.Add(b);
            b.Show();
            b.Place();
        }
        UpdateTray();
        RefreshWindows();
    }
    Forms.Screen screen;
    AB ab;
    bool retiring;
    bool registered, busy, full;
    uint restart;
    [DllImport("user32")]
    static extern uint RegisterWindowMessage(string name);
    double scale;
    StackPanel links = new StackPanel { Orientation = Orientation.Horizontal };
    readonly Grid tasks = new Grid();
    int taskRows, taskColumns;
    static Brush Paint(string hex)
    {
        return (Brush) new BrushConverter().ConvertFromString(hex);
    }
    static Button Btn(object content, string tip, Action click)
    {
        var frame = new FrameworkElementFactory(typeof(Border));
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(5));
        frame.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") {
            RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
        });
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        frame.AppendChild(cp);
        var template = new ControlTemplate(typeof(Button)) { VisualTree = frame };
        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(BackgroundProperty, Paint("#42536A"), "box"));
        frame.Name = "box";
        template.Triggers.Add(hover);
        var b = new Button { Content = content,         ToolTip = tip,
                             Template = template,       Background = Brushes.Transparent,
                             Margin = new Thickness(1), Focusable = false };
        b.Click += delegate
        {
            click();
        };
        return b;
    }
    static void Item(ContextMenu m, string name, Action act)
    {
        var i = new MenuItem { Header = name };
        i.Click += delegate
        {
            try
            {
                act();
            }
            catch (Exception e)
            {
                Error(e);
            }
        };
        m.Items.Add(i);
    }
    ContextMenu Menu(string shortcut = null)
    {
        var m = new ContextMenu();
        if (shortcut != null)
        {
            Item(m, T("OpenLocation"), () => OpenFileLocation(shortcut));
            if (Managed(shortcut))
                Item(m, T("Rename"), () => RenameDialog(shortcut));
            Item(m, T("RemoveShortcut"), () => RemoveLink(shortcut));
            m.Items.Add(new Separator());
        }
        Item(m, T("OpenFolder"), () => Run(folder));
        Item(m, c.Locked ? T("Unlock") : T("Lock"), ToggleLock);
        m.Items.Add(new Separator());
        Item(m, T("Preferences"), Settings);
        Item(m, T("WindowsSettings"), () => Run("ms-settings:taskbar"));
        m.Items.Add(new Separator());
        Item(m, T("Exit"), delegate { app.Shutdown(); });
        return m;
    }
    void RenameDialog(string path)
    {
        var panel = new StackPanel { Margin = new Thickness(16) };
        var dialog = new Window { Title = T("Rename"), Owner = this, Width = 390,
                                  SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                                  WindowStartupLocation = WindowStartupLocation.CenterScreen,
                                  ShowInTaskbar = false, Content = panel };
        var input = new TextBox { Text = ShortcutName(path), Padding = new Thickness(5) };
        AutomationProperties.SetName(input, T("Rename"));
        panel.Children.Add(input);
        var error = new TextBlock { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
        panel.Children.Add(error);
        var controls = new StackPanel { Orientation = Orientation.Horizontal,
                                        HorizontalAlignment = HorizontalAlignment.Right,
                                        Margin = new Thickness(0, 12, 0, 0) };
        var ok = new Button { Content = T("Rename"), IsDefault = true, MinWidth = 100, Height = 28 };
        controls.Children.Add(ok);
        controls.Children.Add(new Button { Content = T("Cancel"), IsCancel = true, MinWidth = 82,
                                           Margin = new Thickness(8, 0, 0, 0) });
        panel.Children.Add(controls);
        dialog.Loaded += delegate { input.Focus(); input.SelectAll(); };
        ok.Click += delegate {
            try
            {
                RenameLink(path, input.Text);
                dialog.DialogResult = true;
            }
            catch (Exception ex)
            {
                error.Text = Explain(ex);
                input.Focus();
            }
        };
        dialog.ShowDialog();
    }
    Bar(Forms.Screen s)
    {
        screen = s;
        Title = "QuickBar 11";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Width = 100;
        Height = c.Height;
        var col = (Color)ColorConverter.ConvertFromString(c.Color);
        col.A = (byte)(255 * c.Alpha / 100);
        Background = new SolidColorBrush(col);
        var root = new DockPanel { Margin = new Thickness(4, Config.VerticalInset, 6, Config.VerticalInset) };
        UseLayoutRounding = true;
        Status(root);
        var logo = new UniformGrid { Rows = 2, Columns = 2, Width = 24, Height = 24,
                                     HorizontalAlignment = HorizontalAlignment.Center };
        for (int i = 0; i < 4; i++)
            logo.Children.Add(
                new Border { Background = Paint(i < 2 ? "#77DAFF" : "#46A5FF"), Margin = new Thickness(1) });
        AddStart(root, logo);
        root.Children.Add(startDivider);
        var scroll =
            new ScrollViewer { Content = links, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
                               VerticalScrollBarVisibility = ScrollBarVisibility.Disabled };
        scroll.PreviewMouseWheel += (o, e) =>
            scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset - Math.Sign(e.Delta) * 120);
        BuildLayout(root, scroll);
        AllowDrop = true;
        DragEnter += DragEffect;
        DragOver += DragEffect;
        Drop += Dropped;
        SourceInitialized += delegate
        {
            ab.hwnd = new WindowInteropHelper(this).Handle;
            ab.size = Marshal.SizeOf(ab);
            ab.msg = 0x8151;
            ab.edge = 3;
            restart = RegisterWindowMessage("TaskbarCreated");
            HwndSource.FromHwnd(ab.hwnd).AddHook(Hook);
            scale = PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice.M11;
            Register();
        };
        Closing += delegate
        {
            if (registered)
            {
                registered = false;
                AppBarMessage(1);
            }
        };
        RefreshLinks();
    }
    H AppBarMessage(int operation)
    {
        // AppBar position requests use shared memory with the first Shell_TrayWnd.
        // Let shell32 talk directly to Explorer for the duration of that call.
        TrayHost.YieldToExplorer(true);
        try { return NativeAppBarMessage(operation, ref ab); }
        finally { TrayHost.YieldToExplorer(false); }
    }
    void Register()
    {
        registered = AppBarMessage(0) != Z;
    }
    H Hook(H h, int msg, H w, H l, ref bool handled)
    {
        if (msg == restart && !TrayHost.Announcing)
        {
            Register();
            Place();
        }
        if (msg == ab.msg && w.ToInt32() == 1)
            Place();
        // Keep focus on the launcher or application until the click is resolved.
        if (msg == 0x21 && ((l.ToInt64() >> 16) & 65535) == 0x201)
        {
            bool task = new System.Windows.Rect(tasks.RenderSize).Contains(Mouse.GetPosition(tasks));
            if (task || new System.Windows.Rect(start.RenderSize).Contains(Mouse.GetPosition(start)))
            {
                handled = true;
                return (H)3; // MA_NOACTIVATE
            }
        }
        if (msg == 0x10 && !retiring)
        {
            Dispatcher.BeginInvoke(new Action(() => app.Shutdown()));
        }
        return Z;
    }
    void Place()
    {
        if (!registered || busy)
            return;
        busy = true;
        var r = screen.Bounds;
        int height = (int)Math.Round(c.HeightForRows(taskRows) * scale);
        ab.rect = new Rect { l = r.Left, r = r.Right, t = r.Bottom - height, b = r.Bottom };
        AppBarMessage(2);
        ab.rect.t = r.Bottom - height;
        if (ab.rect.t >= ab.rect.b)
            ab.rect.t = ab.rect.b - 1;
        AppBarMessage(3);
        var a = ab.rect;
        SetWindowPos(ab.hwnd, Z, a.l, a.t, a.r - a.l, height, 20);
        if (screen.Primary)
            TrayHost.Position(a.l, a.t, a.r - a.l, height);
        busy = false;
    }

    static Image LoadIcon(H h, string path, int size)
    {
        var im = new Image { Width = size, Height = size, Margin = new Thickness(4, 0, 4, 0) };
        H icon = Z;
        try
        {
            if (h != Z)
            {
                SendMessageTimeout(h, 127, (H)2, Z, 2, 40, out icon);
                if (icon == Z)
                    icon = ClassIcon(h, -14);
            }
            else
                icon = ShortcutIcon(path, size);
            if (icon != Z)
                im.Source = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty,
                                                                BitmapSizeOptions.FromEmptyOptions());
        }
        catch
        {
        }
        finally
        {
            if (h == Z && icon != Z)
                DestroyIcon(icon);
        }
        if (im.Source == null)
            im.Source =
                Imaging.CreateBitmapSourceFromHIcon(System.Drawing.SystemIcons.Application.Handle,
                                                    Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        return im;
    }
    static void Run(string p)
    {
        try
        {
            Process.Start(new ProcessStartInfo(p) { UseShellExecute = true });
        }
        catch (Exception e)
        {
            Error(e, T("LaunchFailed") + "\n" + p);
        }
    }
    static void Changed()
    {
        Save();
        foreach (var b in bars)
            b.RefreshLinks();
    }
    void RefreshLinks()
    {
        ContextMenu = Menu();
        links.Children.Clear();
        foreach (var x in c.Links)
        {
            string p = x;
            string name = ShortcutName(p);
            var b = Btn(LoadIcon(Z, p, c.Size), name, () => Run(p));
            AutomationProperties.SetName(b, name);
            b.Width = c.Size + 8;
            b.ContextMenu = Menu(p);
            Point down = new Point();
            b.PreviewMouseLeftButtonDown += (o, e) => down = e.GetPosition(this);
            b.PreviewMouseMove += (o, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed && b.IsPressed &&
                    (down - e.GetPosition(this)).Length > 5)
                {
                    b.ReleaseMouseCapture();
                    DragDrop.DoDragDrop(b, new DataObject("QB11", p), DragDropEffects.Move);
                }
            };
            links.Children.Add(b);
        }
    }
    void DragEffect(object o, DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        if (e.Data.GetDataPresent("QB11"))
            e.Effects = DragDropEffects.Move & e.AllowedEffects;
        else if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Link & e.AllowedEffects;
            if (e.Effects == DragDropEffects.None)
                e.Effects = DragDropEffects.Copy & e.AllowedEffects;
        }
        e.Handled = true;
    }
    void Dropped(object o, DragEventArgs e)
    {
        DragEffect(o, e);
        if (e.Effects == DragDropEffects.None)
            return;
        int i = 0;
        foreach (Button b in links.Children)
        {
            if (e.GetPosition(b).X < b.ActualWidth / 2)
                break;
            i++;
        }
        var p = e.Data.GetData("QB11") as string;
        if (p != null && c.Links.Contains(p))
        {
            if (c.Links.IndexOf(p) < i)
                i--;
            c.Links.Remove(p);
            c.Links.Insert(i, p);
        }
        else if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            AddLinks((string[])e.Data.GetData(DataFormats.FileDrop), i);
            return;
        }
        Changed();
    }
    class TaskView
    {
        public Button button;
        public TextBlock text;
        public ProgressBar progress;
        public int state = -1;

        public void Update(string title, bool minimized, bool active)
        {
            int next = minimized ? 2 : active ? 1 : 0;
            if (state != next)
            {
                state = next;
                button.Background = Paint(state == 1 ? "#285A83" : state == 2 ? "#242932" : "#303B4C");
                text.Foreground = minimized ? Brushes.Silver : Brushes.White;
            }
            string name = (minimized ? "—  " : "") + title;
            if (text.Text != name)
                text.Text = name;
            if ((string)button.ToolTip != title)
            {
                button.ToolTip = title;
                AutomationProperties.SetName(button, title);
            }
        }
    }
    Dictionary<H, TaskView> windows = new Dictionary<H, TaskView>();
    const int WM_SYSCOMMAND = 0x0112, SC_MINIMIZE = 0xF020, SC_MAXIMIZE = 0xF030, SC_RESTORE = 0xF120;
    static void RequestWindowCommand(H h, int command)
    {
        // Let the target handle the request. Direct ShowWindowAsync calls can fail for elevated windows.
        PostMessage(h, WM_SYSCOMMAND, (H)command, Z);
    }
    static void Activate(H h)
    {
        if (IsIconic(h))
            RequestWindowCommand(h, SC_RESTORE);
        if (SetForegroundWindow(h))
            lastForeground = h;
        taskUpdates.Start();
    }
    TaskView Add(H h)
    {
        var row = new DockPanel();
        row.Children.Add(LoadIcon(h, null, c.Size));
        var label = new TextBlock { Foreground = Brushes.White, FontSize = 12,
                                    VerticalAlignment = VerticalAlignment.Center,
                                    TextTrimming = TextTrimming.CharacterEllipsis,
                                    Margin = new Thickness(2, 0, 6, 0) };
        row.Children.Add(label);
        var g = new Grid();
        g.Children.Add(row);
        var progress = new ProgressBar { Height = 3, VerticalAlignment = VerticalAlignment.Bottom,
                                         Visibility = Visibility.Collapsed, Foreground = Brushes.Turquoise };
        g.Children.Add(progress);
        var view = new TaskView();
        bool minimize = false;
        var b = Btn(g, "", delegate {
            if (minimize && !IsIconic(h))
                RequestWindowCommand(h, SC_MINIMIZE);
            else
                Activate(h);
            minimize = false;
        });
        b.PreviewMouseLeftButtonDown += delegate {
            minimize = TaskForeground() == h && !IsIconic(h);
        };
        b.MaxWidth = 285;

        AttachTaskMenu(b, h);
        AttachTaskDrag(b, h);
        tasks.Children.Add(b);
        view.button = b;
        view.text = label;
        view.progress = progress;
        return view;
    }
    int count;
    bool reading;
    void Tick(List<WindowInfo> snapshot)
    {
        TimeNow();
        H front = TaskForeground();
        Rect rect;
        var r = screen.Bounds;
        var buf = new StringBuilder(1024);
        GetClassName(front, buf, 1024);
        bool fs = front != Z && buf.ToString() != "WorkerW" && buf.ToString() != "Progman" &&
                  GetWindowRect(front, out rect) && rect.l <= r.Left && rect.t <= r.Top &&
                  rect.r >= r.Right && rect.b >= r.Bottom;
        if (full != fs)
        {
            full = fs;
            SetWindowPos(ab.hwnd, fs ? (H)1 : (H)(-1), 0, 0, 0, 0, 19);
        }
        var seen = new HashSet<H>();
        foreach (var window in snapshot)
        {
            if (!displays.Shows(screen.DeviceName, window.monitor))
                continue;
            H h = window.handle;
            seen.Add(h);
            TaskView t;
            if (!windows.TryGetValue(h, out t))
                windows[h] = t = Add(h);
            t.Update(window.title, window.minimized, h == front);
        }
        foreach (var key in windows.Keys.Where(k => !seen.Contains(k)).ToArray())
        {
            tasks.Children.Remove(windows[key].button);
            windows.Remove(key);
        }
        FitTasks();
        if (c.Progress && !reading && windows.Count > 0 && ++count % 5 == 0)
        {
            var pair = windows.ElementAt(count / 5 % windows.Count);
            int pid;
            GetWindowThreadProcessId(pair.Key, out pid);
            if (pid == ownPid)
                return;
            reading = true;
            System.Threading.ThreadPool.QueueUserWorkItem(delegate {
                double value = -1;
                try
                {
                    var el = AutomationElement.FromHandle(pair.Key).FindFirst(
                        TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty,
                                                                     ControlType.ProgressBar));
                    object pattern;
                    if (el != null && !el.Current.IsOffscreen &&
                        el.TryGetCurrentPattern(RangeValuePattern.Pattern, out pattern))
                    {
                        var a = ((RangeValuePattern)pattern).Current;
                        if (a.Maximum > a.Minimum)
                            value = 100 * (a.Value - a.Minimum) / (a.Maximum - a.Minimum);
                    }
                }
                catch
                {
                }
                Dispatcher.BeginInvoke(new Action(delegate {
                    reading = false;
                    pair.Value.progress.Visibility = value >= 0 ? Visibility.Visible : Visibility.Collapsed;
                    if (value >= 0)
                        pair.Value.progress.Value = value;
                }));
            });
        }
    }

    const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static Slider Range(StackPanel p, string name, int n, int min, int max)
    {
        var t = new TextBlock { Text = name + "   " + n, Margin = new Thickness(0, 12, 0, 4) };
        p.Children.Add(t);
        var s = new Slider { Minimum = min, Maximum = max, IsSnapToTickEnabled = true, Value = n };
        s.ValueChanged += delegate
        {
            t.Text = name + "   " + s.Value;
        };
        p.Children.Add(s);
        return s;
    }
    static CheckBox Check(StackPanel p, string name, bool yes)
    {
        var b = new CheckBox { Content = name, IsChecked = yes, Foreground = Brushes.White,
                               Margin = new Thickness(0, 12, 0, 0) };
        p.Children.Add(b);
        return b;
    }
    static void Settings()
    {
        if (prefs != null)
        {
            ShowWindowAsync(new WindowInteropHelper(prefs).Handle, 9);
            prefs.Activate();
            return;
        }
        var p = new StackPanel { Margin = new Thickness(24) };
        prefs = new Window { Title = "QuickBar 11",
                             Width = 410,
                             MaxHeight = SystemParameters.WorkArea.Height,
                             SizeToContent = SizeToContent.Height,
                             ResizeMode = ResizeMode.NoResize,
                             WindowStartupLocation = WindowStartupLocation.CenterScreen,
                             Background = Paint("#161C27"),
                             Foreground = Brushes.White,
                             Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility =
                                                                           ScrollBarVisibility.Auto } };
        prefs.Closed += delegate
        {
            prefs = null;
        };
        p.Children.Add(new TextBlock { Text = T("Settings"), FontSize = 22 });
        var languageRow = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        languageRow.Children.Add(new TextBlock { Text = T("Language"), Width = 115,
                                                 VerticalAlignment = VerticalAlignment.Center });
        var language = new ComboBox { ItemsSource = new[] { T("Auto"), "Norsk", "English" },
                                      SelectedIndex = Math.Max(0, Array.IndexOf(languageCodes, c.Language)),
                                      Padding = new Thickness(5) };
        AutomationProperties.SetName(language, T("Language"));
        languageRow.Children.Add(language);
        p.Children.Add(languageRow);
        var rows = Range(p, T("WindowRows"), c.WindowRows, 1, Config.MaxWindowRows);
        rows.LargeChange = 1;
        var sz = Range(p, T("IconSize"), c.Size, 14, 44);
        var alpha = Range(p, T("Opacity"), c.Alpha, 25, 100);
        p.Children.Add(new TextBlock { Text = T("Color"), Margin = new Thickness(0, 12, 0, 5) });
        var color = new TextBox { Text = c.Color, Padding = new Thickness(5) };
        p.Children.Add(color);
        var themes = new[] { "auto", "light", "dark" };
        p.Children.Add(new TextBlock { Text = T("MenuTheme"), Margin = new Thickness(0, 12, 0, 4) });
        var theme = new ComboBox { ItemsSource = new[] { T("Auto"), T("Light"), T("Dark") },
                                   SelectedIndex = Math.Max(0, Array.IndexOf(themes, c.MenuTheme)),
                                   Padding = new Thickness(5) };
        AutomationProperties.SetName(theme, T("MenuTheme"));
        p.Children.Add(theme);
        var progress = Check(p, T("Progress"), c.Progress);
        var locked = Check(p, T("LockLayout"), c.Locked);
        locked.ToolTip = T("LockHint");
        Action enableSize = delegate
        {
            rows.IsEnabled = sz.IsEnabled = locked.IsChecked != true;
            rows.Opacity = sz.Opacity = rows.IsEnabled ? 1 : 0.45;
        };
        locked.Checked += delegate
        {
            enableSize();
        };
        locked.Unchecked += delegate
        {
            enableSize();
        };
        enableSize();
        syncLayoutSettings = delegate
        {
            rows.Value = c.WindowRows;
            sz.Value = c.Size;
            locked.IsChecked = c.Locked;
        };
        prefs.Closed += delegate
        {
            syncLayoutSettings = null;
        };
        var auto = Check(p, T("Startup"),
                         Registry.GetValue(@"HKEY_CURRENT_USER\" + runKey, "QuickBar11", null) != null);
        var ok = new Button { Content = T("Save"), Height = 34, Margin = new Thickness(0, 20, 0, 0),
                              IsDefault = true };
        p.Children.Add(ok);
        ok.Click += delegate
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(color.Text, "^#[0-9a-fA-F]{6}$"))
            {
                MessageBox.Show(T("InvalidColor"));
                return;
            }
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(runKey))
                {
                    if (auto.IsChecked == true)
                        key.SetValue("QuickBar11", "\"" + Forms.Application.ExecutablePath + "\"");
                    else
                        key.DeleteValue("QuickBar11", false);
                }
                c.Language = languageCodes[language.SelectedIndex];
                ApplyLanguage();
                c.Size = (int)sz.Value;
                c.SetWindowRows((int)rows.Value);
                c.Alpha = (int)alpha.Value;
                c.Color = color.Text;
                c.MenuTheme = themes[theme.SelectedIndex];
                c.Progress = progress.IsChecked == true;
                c.Locked = locked.IsChecked == true;
                Save();
                prefs.Close();
                Rebuild();
            }
            catch (Exception e)
            {
                Error(e);
            }
        };
        prefs.Show();
        prefs.Activate();
    }
}
