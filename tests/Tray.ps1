# Interactive integration test. Run with QuickBar 11 v1.8 or newer already open
# as the same user. Temporarily adds notification icons and clicks a test icon.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
Add-Type -ReferencedAssemblies System.Windows.Forms,System.Drawing @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public sealed class TraySample : NativeWindow, IDisposable {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Data {
        public int size;
        public IntPtr window;
        public int id, flags, callback;
        public IntPtr image;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string tip;
        public int state, mask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string info;
        public int version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string title;
        public int infoFlags;
        public Guid guid;
        public IntPtr balloon;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Identifier {
        public int size;
        public IntPtr window;
        public int id;
        public Guid guid;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int x, y, right, bottom; }
    [DllImport("shell32", CharSet = CharSet.Unicode)]
    static extern bool Shell_NotifyIcon(int operation, ref Data data);
    [DllImport("shell32")]
    static extern int Shell_NotifyIconGetRect(ref Identifier icon, out Bounds bounds);
    [DllImport("user32")]
    static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32")]
    static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32")]
    static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")]
    static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string name, string title);
    [DllImport("user32")]
    static extern void mouse_event(int flags, int x, int y, int data, IntPtr extra);
    const int Callback = 0x8102;
    readonly List<Data> icons = new List<Data>();
    public readonly List<string> Events = new List<string>();
    public TraySample() { CreateHandle(new CreateParams()); }
    protected override void WndProc(ref Message m) {
        if (m.Msg == Callback) {
            int data = m.LParam.ToInt32();
            int id = data >> 16;
            Events.Add((id == 0 ? m.WParam.ToInt32() : id) + "/" + (data & 65535));
        }
        base.WndProc(ref m);
    }
    public void Add(int id) {
        var data = new Data { size = Marshal.SizeOf(typeof(Data)), window = Handle,
            id = id, flags = 7, callback = Callback, image = SystemIcons.Information.Handle,
            tip = "QuickBar sample " + id };
        if (id == 2) { data.guid = new Guid("c8212920-13c3-433b-acd2-f05d23355bac"); data.flags |= 32; }
        if (!Shell_NotifyIcon(0, ref data)) throw new Exception("Add failed");
        icons.Add(data);
        if (id == 2) {
            data.version = 4;
            if (!Shell_NotifyIcon(4, ref data)) throw new Exception("SetVersion failed");
        }
        data.flags &= ~1;
        data.image = SystemIcons.Warning.Handle;
        data.tip += " updated";
        if (!Shell_NotifyIcon(1, ref data)) throw new Exception("Modify failed");
    }
    public Rectangle Rect(int index) {
        Data d = icons[index];
        var id = new Identifier { size = Marshal.SizeOf(typeof(Identifier)),
                                  window = Handle, id = d.id, guid = d.guid };
        Bounds r;
        if (Shell_NotifyIconGetRect(ref id, out r) != 0) throw new Exception("Missing rectangle");
        return Rectangle.FromLTRB(r.x,r.y,r.right,r.bottom);
    }
    public static void CheckHidden() {
        foreach (string cls in new[] {"Shell_TrayWnd", "Shell_SecondaryTrayWnd"}) {
            var h = IntPtr.Zero;
            while ((h = FindWindowEx(IntPtr.Zero,h,cls,null)) != IntPtr.Zero)
                if (IsWindowVisible(h)) throw new Exception("Exposed taskbar");
        }
    }
    public void Click(int index, int pid, bool right) {
        Rectangle r = Rect(index);
        var p = new Point(r.Left+r.Width/2, r.Top+r.Height/2);
        int actual;
        GetWindowThreadProcessId(WindowFromPoint(p),out actual);
        if (actual != pid) throw new Exception("Test icon not on QuickBar");
        Cursor.Position = p;
        System.Threading.Thread.Sleep(50);
        if (Cursor.Position != p || Rect(index) != r)
            throw new Exception("Pointer " + Cursor.Position + " expected " + p + ", icon " + Rect(index) + " expected " + r);
        mouse_event(right ? 8 : 2, 0,0,0, IntPtr.Zero);
        System.Threading.Thread.Sleep(35);
        mouse_event(right ? 16 : 4, 0,0,0, IntPtr.Zero);
    }
    public void Dispose() {
        foreach (Data icon in icons) {
            var d = icon;
            Shell_NotifyIcon(2, ref d);
        }
        icons.Clear();
        DestroyHandle();
    }
}
"@
function Wait-Messages([int]$ms) {
    $time = [Diagnostics.Stopwatch]::StartNew()
    while ($time.ElapsedMilliseconds -lt $ms) {
        [Windows.Forms.Application]::DoEvents()
        Start-Sleep -Milliseconds 15
    }
}
$bar = @(Get-Process -Name QuickBar11,QuickBar11-Portable -ErrorAction SilentlyContinue)
if ($bar.Count -ne 1) { throw 'Start one copy of QuickBar 11 before this test.' }
$original = [Windows.Forms.Cursor]::Position
try {
    foreach ($count in 32, 2, 15) {
        $sample = [TraySample]::new()
        try {
            foreach ($id in 1..$count) { $sample.Add($id) }
            Wait-Messages 1400
            [TraySample]::CheckHidden()
            $bounds = foreach ($index in 0..($count-1)) { $sample.Rect($index) }
            if (($bounds | Sort-Object X,Y -Unique).Count -ne $count -or
                ($bounds | Where-Object { $_.Width -le 0 -or $_.Height -le 0 })) {
                throw 'Missing or overlapping icons'
            }
            foreach ($index in 0,1) {
                $sample.Click($index,$bar[0].Id,$false)
                Wait-Messages 70
                $sample.Click($index,$bar[0].Id,$false)
                Wait-Messages 90
                $sample.Click($index,$bar[0].Id,$true)
                Wait-Messages 180
            }
            foreach ($expected in '1/513','1/514','1/515','1/517','2/513','2/514','2/515','2/517','2/1024','2/123') {
                if (!$sample.Events.Contains($expected)) { throw "Missing $expected in $($sample.Events)" }
            }
            [TraySample]::CheckHidden()
        } finally {
            $sample.Dispose()
        }
        Wait-Messages 1100
        if ($bar[0].HasExited) { throw 'QuickBar exited during icon removal' }
        Write-Output "Passed $count icons, legacy and v4 callbacks, live icon changes and removal."
    }
} finally {
    [Windows.Forms.Cursor]::Position = $original
}
