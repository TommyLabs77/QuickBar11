using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
using H = System.IntPtr;

static class WinEvents
{
    public delegate void Handler(H hook, int type, H h, int obj, int child, int thread, int time);
    [DllImport("user32")]
    static extern H SetWinEventHook(int min, int max, H module, Handler handler, int pid, int thread, int flags);
    [DllImport("user32")]
    static extern bool UnhookWinEvent(H hook);

    // Out-of-context events are delivered on the registering UI thread.
    public static H Listen(int first, int last, Handler handler, int pid = 0)
    {
        return SetWinEventHook(first, last, H.Zero, handler, pid, 0, 0);
    }

    public static void Remove(ref H hook)
    {
        if (hook != H.Zero)
            UnhookWinEvent(hook);
        hook = H.Zero;
    }
}

// One session order across all bars. Window titles, activation and monitor changes
// never identify a task. Explicit row breaks allow dragging into a still empty row.
sealed class TaskOrder
{
    readonly List<H> order = new List<H>();
    readonly Dictionary<H, int> rows = new Dictionary<H, int>();

    public void Update(IEnumerable<H> handles, Func<H, bool> alive)
    {
        foreach (var h in order.Where(h => !alive(h)).ToArray())
        {
            order.Remove(h);
            rows.Remove(h);
        }
        foreach (var h in handles)
            if (!order.Contains(h))
                order.Add(h);
    }

    public Dictionary<H, int> Slots(Func<H, bool> visible, int columns, int rowCount)
    {
        var items = order.Where(visible).ToArray();
        var slots = new Dictionary<H, int>();
        int next = 0;
        for (int i = 0; i < items.Length; i++)
        {
            int row;
            if (rows.TryGetValue(items[i], out row))
            {
                // Leave room for every remaining button when the bar becomes narrower.
                int limit = columns * rowCount - (items.Length - i);
                next = Math.Max(next, Math.Min(limit, Math.Min(row, rowCount - 1) * columns));
            }
            slots.Add(items[i], next++);
        }
        return slots;
    }

    public void Move(H h, int target, int columns, Dictionary<H, int> slots)
    {
        int source;
        if (!slots.TryGetValue(h, out source) || target == source)
            return;
        var visible = order.Where(slots.ContainsKey).ToList();
        int origin = visible.IndexOf(h);
        // Moving the first button out of a manually started row must not pull
        // its neighbour up into the unused space at the end of the previous row.
        if (source > 0 && (origin == 0 || slots[visible[origin - 1]] + 1 < source) &&
            origin + 1 < visible.Count && slots[visible[origin + 1]] / columns == source / columns)
            rows[visible[origin + 1]] = source / columns;
        int row = target / columns;
        int index = visible.FindIndex(x => slots[x] >= target);
        bool occupied = index >= 0 && slots[visible[index]] == target;
        if (index < 0)
            index = visible.Count;
        if (!occupied && source < target)
            index--;
        visible.Remove(h);
        order.Remove(h);
        int at = index < visible.Count ? order.IndexOf(visible[index])
                 : visible.Count == 0 ? order.Count : order.IndexOf(visible.Last()) + 1;
        order.Insert(at, h);
        rows[h] = row;
    }
}

partial class Bar
{
    static readonly TaskOrder taskOrder = new TaskOrder();
    Dictionary<H, int> slots = new Dictionary<H, int>();

    [DllImport("user32")]
    static extern bool IsWindow(H h);

    class WindowInfo
    {
        public H handle;
        public string title, monitor;
        public bool minimized;
    }

    static bool TaskCandidate(int style, int ex, bool owned, bool visibleOwner, bool titled, bool minimized)
    {
        const int Child = 0x40000000, Caption = 0x00C00000, SystemMenu = 0x80000;
        const int MinimizeBox = 0x20000, MaximizeBox = 0x10000, ThickFrame = 0x40000;
        const int AppWindow = 0x40000, ToolWindow = 0x80, NoActivate = 0x08000000;
        if ((style & Child) != 0)
            return false;
        if ((ex & AppWindow) != 0)
            return true;
        if ((ex & (ToolWindow | NoActivate)) != 0)
            return false;
        bool framed = (style & Caption) == Caption || (style & SystemMenu) != 0;
        // A document can have a visible owner and still be independently minimizable.
        // Keep separate buttons for those HWNDs without adding ordinary modal dialogs.
        if (visibleOwner)
            return minimized || (framed && ((style & MinimizeBox) != 0 ||
                                  (style & (MaximizeBox | ThickFrame)) == (MaximizeBox | ThickFrame)));
        // Some apps use an invisible owner for their main window. Exclude transient popups.
        if (owned)
            return minimized || (framed && titled);
        return minimized || titled || framed;
    }

    static List<WindowInfo> ScanWindows(bool locate)
    {
        var result = new List<WindowInfo>();
        var buf = new StringBuilder(1024);
        EnumWindows(delegate(H h, H dummy) {
            int cloak;
            if (!IsWindowVisible(h) || bars.Any(x => x.ab.hwnd == h) ||
                (DwmGetWindowAttribute(h, 14, out cloak, 4) == 0 && cloak != 0))
                return true;
            GetClassName(h, buf, buf.Capacity);
            string cls = buf.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" ||
                cls == "Shell_SecondaryTrayWnd" || cls == "#32768" || cls == "tooltips_class32")
                return true;
            H owner = GetWindow(h, 4);
            bool minimized = IsIconic(h);
            string title = GetWindowText(h, buf, buf.Capacity) > 0 ? buf.ToString().Trim() : "";
            if (!TaskCandidate(GetWindowLong(h, -16), GetWindowLong(h, -20), owner != Z,
                               owner != Z && IsWindowVisible(owner), title.Length > 0, minimized))
                return true;
            if (title.Length == 0)
                title = ProgramName(h) ?? cls;
            // Screen.FromHandle uses MonitorFromWindow (the pre-minimize bounds for iconic windows).
            result.Add(new WindowInfo { handle = h, title = title, minimized = minimized,
                                        monitor = locate ? Forms.Screen.FromHandle(h).DeviceName : null });
            return true;
        }, Z);
        return result;
    }

    static void RefreshWindows()
    {
        var snapshot = ScanWindows(displays.Targets.Length > 1);
        taskOrder.Update(snapshot.Select(x => x.handle), IsWindow);
        foreach (var bar in bars)
            bar.Tick(snapshot);
    }

    const int NameChanged = 0x800C, ForegroundChanged = 3, MinimizeStart = 0x16, MinimizeEnd = 0x17;
    static readonly WinEvents.Handler onTaskEvent = OnTaskEvent;
    static H titleHook, foregroundHook, minimizeHook;
    static H lastForeground;
    static readonly DispatcherTimer taskUpdates = new DispatcherTimer();
    static readonly HashSet<H> changedTitles = new HashSet<H>();

    // Windows can report no foreground window during mouse activation.
    // Use the last confirmed handle, independent of button repaint timing.
    static H TaskForeground()
    {
        H front = GetForegroundWindow();
        if (front != Z)
            lastForeground = front;
        return lastForeground;
    }

    static void ObserveTasks()
    {
        taskUpdates.Interval = TimeSpan.FromMilliseconds(25);
        taskUpdates.Tick += UpdateTasks;
        titleHook = WinEvents.Listen(NameChanged, NameChanged, onTaskEvent);
        foregroundHook = WinEvents.Listen(ForegroundChanged, ForegroundChanged, onTaskEvent);
        minimizeHook = WinEvents.Listen(MinimizeStart, MinimizeEnd, onTaskEvent);
    }

    static void StopObservingTasks()
    {
        WinEvents.Remove(ref titleHook);
        WinEvents.Remove(ref foregroundHook);
        WinEvents.Remove(ref minimizeHook);
        taskUpdates.Stop();
        taskUpdates.Tick -= UpdateTasks;
        changedTitles.Clear();
    }

    static void OnTaskEvent(H hook, int type, H h, int obj, int child, int thread, int time)
    {
        if (h == Z || obj != 0 || child != 0)
            return;
        if (type == ForegroundChanged)
            lastForeground = h;
        if (type == NameChanged)
        {
            if (!bars.Any(b => b.windows.ContainsKey(h)))
                return;
            changedTitles.Add(h);
        }
        // Coalesce bursts without postponing the first update. The regular
        // scan still handles new windows, empty captions and missed events.
        taskUpdates.Start();
    }

    static void UpdateTasks(object sender, EventArgs e)
    {
        taskUpdates.Stop();
        H front = TaskForeground();
        var buf = new StringBuilder(1024);
        foreach (var bar in bars)
            foreach (var pair in bar.windows)
            {
                H h = pair.Key;
                string title = (string)pair.Value.button.ToolTip;
                if (changedTitles.Contains(h) && GetWindowText(h, buf, buf.Capacity) > 0)
                {
                    string caption = buf.ToString().Trim();
                    if (caption.Length != 0)
                        title = caption;
                }
                pair.Value.Update(title, IsIconic(h), h == front);
            }
        changedTitles.Clear();
    }

    void PositionTasks()
    {
        slots = taskOrder.Slots(windows.ContainsKey, taskColumns, taskRows);
        foreach (var pair in slots)
        {
            var button = windows[pair.Key].button;
            Grid.SetRow(button, pair.Value / taskColumns);
            Grid.SetColumn(button, pair.Value % taskColumns);
        }
    }

    void AttachTaskDrag(Button button, H h)
    {
        Point down = new Point();
        bool dragging = false;
        button.PreviewMouseLeftButtonDown += (sender, e) => down = e.GetPosition(tasks);
        Action<Point> move = p =>
        {
            if (!button.IsMouseCaptured || tasks.ActualWidth <= 0 || tasks.ActualHeight <= 0)
                return;
            if (!dragging && Math.Abs(p.X - down.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(p.Y - down.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;
            dragging = true;
            button.Cursor = Cursors.Arrow;
            button.Opacity = 0.75;
            if (p.X < 0 || p.Y < 0 || p.X >= tasks.ActualWidth || p.Y >= tasks.ActualHeight)
                return;
            int column = (int)(p.X * taskColumns / tasks.ActualWidth);
            int row = (int)(p.Y * taskRows / tasks.ActualHeight);
            taskOrder.Move(h, row * taskColumns + column, taskColumns, slots);
            foreach (var bar in bars)
                bar.PositionTasks();
        };
        button.PreviewMouseMove += (sender, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                move(e.GetPosition(tasks));
        };
        button.PreviewMouseLeftButtonUp += (sender, e) =>
        {
            // A quick flick may deliver the release before the last move.
            move(e.GetPosition(tasks));
            if (!dragging)
                return;
            // Suppress the ordinary button click after a drag.
            e.Handled = true;
            button.ReleaseMouseCapture();
        };
        button.LostMouseCapture += delegate
        {
            dragging = false;
            button.Cursor = null;
            button.Opacity = 1;
        };
    }
}
