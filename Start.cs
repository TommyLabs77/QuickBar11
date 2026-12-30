using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Controls.Primitives;
using H = System.IntPtr;

partial class Bar
{
    [ComImport, Guid("2246EA2D-CAEA-4444-A3C4-6DE827E44313"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAppVisibility
    {
        [PreserveSig]
        int GetAppVisibilityOnMonitor(H monitor, out int state);
        [PreserveSig]
        int IsLauncherVisible(out int visible);
    }
    static IAppVisibility launcher;
    static long nextRetry;
    static bool LauncherOpen()
    {
        if (launcher == null && DateTime.UtcNow.Ticks < nextRetry)
            return false;
        try
        {
            if (launcher == null)
                launcher = (IAppVisibility)Activator.CreateInstance(
                    Type.GetTypeFromCLSID(new Guid("7E5FE3D9-985F-4908-91F9-EE19F9FD1514")));
            int state;
            if (launcher.IsLauncherVisible(out state) >= 0)
                return state != 0;
        }
        catch (COMException)
        {
        }
        catch (InvalidCastException)
        {
        }
        launcher = null;
        nextRetry = DateTime.UtcNow.AddSeconds(1).Ticks;
        return false;
    }
    static readonly DispatcherTimer startTimer = new DispatcherTimer();
    static void ObserveStart()
    {
        startTimer.Interval = TimeSpan.FromMilliseconds(100);
        startTimer.Tick += delegate
        {
            bool shown = LauncherOpen();
            foreach (var bar in bars)
                bar.Highlight(shown);
        };
        startTimer.Start();
    }
    Button start;
    readonly Grid startContent = new Grid();
    Border marker;
    bool closingStart;
    void Highlight(bool shown)
    {
        marker.Visibility = shown ? Visibility.Visible : Visibility.Hidden;
        start.Background = shown ? activeStart : Brushes.Transparent;
    }
    static readonly Brush activeStart = Paint("#235682");
    void AddStart(DockPanel root, UniformGrid logo)
    {
        marker =
            new Border { Background = Paint("#70DEFF"), Height = 3, Width = 25,
                         VerticalAlignment = VerticalAlignment.Bottom, CornerRadius = new CornerRadius(2) };
        logo.VerticalAlignment = VerticalAlignment.Center;
        startContent.Children.Add(logo);
        startContent.Children.Add(marker);
        start = Btn(startContent, T("Start"), ToggleStart);
        start.Width = 41;
        root.Children.Add(start);
        Highlight(LauncherOpen());
        start.PreviewMouseLeftButtonDown += delegate
        {
            closingStart = LauncherOpen();
        };
    }
    // Keep focus in the launcher until the button decides which action to take.
    bool StartPress(H message)
    {
        if (((message.ToInt64() >> 16) & 65535) != 0x201)
            return false;
        var p = System.Windows.Input.Mouse.GetPosition(start);
        return p.X >= 0 && p.Y >= 0 && p.X < start.ActualWidth && p.Y < start.ActualHeight;
    }
    // QuickBar is x64. INPUT contains an aligned union of 32 bytes.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct KeyboardInput
    {
        [FieldOffset(0)]
        public uint type;
        [FieldOffset(8)]
        public ushort key;
        [FieldOffset(12)]
        public uint flags;
    }
    [DllImport("user32")]
    static extern uint SendInput(uint n, KeyboardInput[] inputs, int size);
    void ToggleStart()
    {
        bool visible = LauncherOpen();
        if (closingStart || visible)
        {
            closingStart = false;
            if (visible)
                SetForegroundWindow(ab.hwnd);
            return;
        }
        SendInput(2,
                  new[] { new KeyboardInput { type = 1, key = 91, flags = 1 },
                          new KeyboardInput { type = 1, key = 91, flags = 3 } },
                  40);
    }
}
