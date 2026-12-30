using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using H = System.IntPtr;

// Shell_NotifyIcon sends a fixed-width, 32-bit wire representation to the first
// Shell_TrayWnd. Keep Explorer in the loop for balloons, shell services and exit.
static class TrayHost
{
    const string ClassName = "Shell_TrayWnd";
    const int CopyData = 0x4A, Add = 0, Modify = 1, Delete = 2, SetVersion = 4;
    const int Message = 1, Icon = 2, Tip = 4, State = 8, GuidFlag = 32;
    static readonly H Z = H.Zero;
    static readonly WindowProc callback = Receive;
    static readonly H module = Marshal.GetHINSTANCE(typeof(TrayHost).Module);
    static H host, showHook;
    static System.Drawing.Rectangle position;
    static int created;
    static DateTime nextSecurityRequest;
    static int securityRequests;
    public static bool Announcing { get; private set; }
    public static H Explorer { get; private set; }
    public static readonly List<Item> Items = new List<Item>();
    public static bool Changed;

    delegate H WindowProc(H h, int msg, H w, H l);
    delegate void WinEvent(H hook, int type, H h, int obj, int child, int thread, int time);
    static readonly WinEvent onShow = OnShow;
    [DllImport("user32")]
    static extern H SetWinEventHook(int min, int max, H module, WinEvent handler, int pid, int thread, int flags);
    [DllImport("user32")]
    static extern bool UnhookWinEvent(H hook);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WindowClass
    {
        public int style;
        public WindowProc proc;
        public int classExtra, windowExtra;
        public H instance, icon, cursor, brush;
        public string menu, name;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Packet
    {
        public H type;
        public int length;
        public H data;
    }
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern ushort RegisterClass(ref WindowClass wc);
    [DllImport("user32", CharSet = CharSet.Unicode)]
    static extern bool UnregisterClass(string name, H module);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern H CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w,
                                   int height, H parent, H menu, H instance, H param);
    [DllImport("user32", CharSet = CharSet.Unicode)]
    static extern H DefWindowProc(H h, int msg, H w, H l);
    [DllImport("user32")]
    static extern bool DestroyWindow(H h);
    [DllImport("user32")]
    static extern H FindWindowEx(H parent, H after, string name, string title);
    [DllImport("user32")]
    static extern bool SetWindowPos(H h, H after, int x, int y, int w, int height, int flags);
    [DllImport("user32")]
    static extern int RegisterWindowMessage(string name);
    [DllImport("user32")]
    static extern bool SendNotifyMessage(H h, int msg, H w, H l);
    [DllImport("user32")]
    static extern H SendMessageTimeout(H h, int msg, H w, H l, int flags, int timeout, out H result);
    [DllImport("user32")]
    static extern bool PostMessage(H h, int msg, H w, H l);
    [DllImport("user32")]
    static extern uint GetWindowThreadProcessId(H h, out int pid);
    delegate bool Visit(H h, H param);
    [DllImport("user32")]
    static extern bool EnumWindows(Visit visit, H param);
    [DllImport("user32")]
    static extern bool AllowSetForegroundWindow(int pid);

    public static void Start()
    {
        var wc = new WindowClass { name = ClassName, proc = callback, instance = module };
        if (RegisterClass(ref wc) == 0)
            throw new System.ComponentModel.Win32Exception();
        // WS_EX_NOACTIVATE | TOOLWINDOW | TOPMOST, WS_POPUP, never shown.
        host = CreateWindowEx(0x08000088, ClassName, "", unchecked((int)0x80000000),
                              position.X, position.Y, position.Width, position.Height, Z, Z, module, Z);
        if (host == Z)
            throw new System.ComponentModel.Win32Exception();
        created = RegisterWindowMessage("TaskbarCreated");
    }

    public static void Stop()
    {
        if (host == Z)
            return;
        if (showHook != Z)
            UnhookWinEvent(showHook);
        DestroyWindow(host);
        host = Z;
        UnregisterClass(ClassName, module);
    }

    static void OnShow(H hook, int type, H h, int obj, int child, int thread, int time)
    {
        if (host == Z || hook != showHook || obj != 0 || child != 0)
            return;
        if (h == Explorer || h == FindWindowEx(Z, Z, "Shell_SecondaryTrayWnd", null))
            Shell.Hide();
    }

    public static void Position(int x, int y, int width, int height)
    {
        position = new System.Drawing.Rectangle(x, y, width, height);
        if (host != Z)
            SetWindowPos(host, Z, x, y, width, height, 0x14);
    }

    static int appBarDepth;
    public static void YieldToExplorer(bool start)
    {
        int depth = start ? appBarDepth++ : --appBarDepth;
        if (depth == 0 && host != Z)
            SetWindowPos(host, start ? (H)1 : (H)(-1), 0, 0, 0, 0, 0x13);
    }

    public static void Refresh()
    {
        if (host == Z)
            return;
        H first = FindWindowEx(Z, Z, ClassName, null);
        H explorer = first == host ? FindWindowEx(Z, host, ClassName, null) : first;
        if (first != host && appBarDepth == 0)
            SetWindowPos(host, (H)(-1), 0, 0, 0, 0, 0x13);
        if (Explorer != explorer)
        {
            Explorer = explorer;
            if (showHook != Z)
                UnhookWinEvent(showHook);
            int pid;
            // EVENT_OBJECT_SHOW for Explorer windows. The periodic refresh also
            // covers a restart, missed events and additional secondary monitors.
            showHook = explorer != Z && GetWindowThreadProcessId(explorer, out pid) != 0
                ? SetWinEventHook(0x8002, 0x8002, Z, onShow, pid, 0, 0) : Z;
            if (Explorer != Z && created != 0)
            {
                securityRequests = 0;
                nextSecurityRequest = DateTime.UtcNow.AddSeconds(1);
                // Ask for existing icons after all AppBars have reserved their positions.
                Announcing = true;
                try { SendNotifyMessage((H)0xffff, created, Z, Z); }
                finally { Announcing = false; }
            }
        }
        if (Items.RemoveAll(item => !item.Alive) > 0)
            Changed = true;
        if (Explorer != Z && created != 0 && securityRequests < 2 && DateTime.UtcNow >= nextSecurityRequest)
            RequestSecurityIcon();
    }

    static void RequestSecurityIcon()
    {
        // Windows Security may still be initializing during TaskbarCreated.
        // Retry only that tray process, without opening it or clicking its icon.
        if (Items.Exists(i => i.guid == SystemTray.WindowsSecurity && (i.inactive ||
            (i.image != null && i.message != 0 && !String.IsNullOrWhiteSpace(i.tip) &&
             !SystemTray.IsSecurityProcessName(i.tip)))))
        {
            securityRequests = 2;
            return;
        }
        securityRequests++;
        nextSecurityRequest = DateTime.UtcNow.AddSeconds(3);
        H window = FindWindowEx(Z, Z, "SecHealth Window Class", null);
        int pid;
        if (window == Z || GetWindowThreadProcessId(window, out pid) == 0)
            return;
        EnumWindows(delegate(H h, H unused) {
            int owner;
            if (GetWindowThreadProcessId(h, out owner) != 0 && owner == pid)
                SendNotifyMessage(h, created, Z, Z);
            return true;
        }, Z);
    }

    public sealed class Item
    {
        public H owner;
        public int pid, id, message, version;
        public Guid guid;
        public string tip;
        string processName;
        public string OrderKey
        {
            get
            {
                if (guid != Guid.Empty)
                    return guid.ToString();
                // Unlike a window handle, the executable name survives a restart.
                if (processName == null)
                {
                    try
                    {
                        using (var process = System.Diagnostics.Process.GetProcessById(pid))
                            processName = process.ProcessName.ToLowerInvariant();
                    }
                    catch (ArgumentException) {}
                    catch (InvalidOperationException) {}
                    catch (System.ComponentModel.Win32Exception) {}
                }
                return "app:" + processName + ":" + id;
            }
        }
        public BitmapSource image;
        public bool inactive;
        public System.Drawing.Rectangle bounds;
        public bool Alive
        {
            get
            {
                int current;
                return GetWindowThreadProcessId(owner, out current) != 0 && current == pid;
            }
        }
        public void Notify(int code)
        {
            if (message < 0x400 || !Alive)
                return;
            if (code >= 0x201 && code <= 0x209)
                AllowSetForegroundWindow(pid);
            var p = System.Windows.Forms.Cursor.Position;
            H w = version >= 4 ? Pack(p.X, p.Y) : (H)(long)(uint)id;
            H l = version >= 4 ? Pack(code, id) : (H)code;
            PostMessage(owner, message, w, l);
            if (version >= 3 && (code == 0x202 || code == 0x205))
                Notify(code == 0x202 ? 0x400 : 0x7b); // NIN_SELECT / WM_CONTEXTMENU
        }
    }

    static H Pack(int lo, int hi)
    {
        return (H)((lo & 65535) | (hi << 16));
    }

    static Item Find(H owner, int id, Guid guid)
    {
        return Items.Find(i => guid != Guid.Empty ? i.guid == guid : i.owner == owner && i.id == id);
    }

    static bool Update(Packet packet)
    {
        H data = packet.data;
        int op = Marshal.ReadInt32(data, 4), flags = Marshal.ReadInt32(data, 20);
        H owner = (H)Marshal.ReadInt32(data, 12);
        int id = Marshal.ReadInt32(data, 16);
        Guid guid = (flags & GuidFlag) != 0 && packet.length >= 960
            ? (Guid)Marshal.PtrToStructure(data + 944, typeof(Guid)) : Guid.Empty;
        Item item = Find(owner, id, guid);
        if (op == Delete)
        {
            if (item != null)
                Changed |= Items.Remove(item);
            return true;
        }
        if (op == SetVersion)
        {
            if (item != null && packet.length >= 812)
                item.version = Marshal.ReadInt32(data, 808);
            return item != null;
        }
        if (op != Add && op != Modify)
            return false;
        int pid;
        if (GetWindowThreadProcessId(owner, out pid) == 0)
            return false;
        if (item == null)
        {
            // Returning false for an incomplete initial MODIFY prompts a full ADD.
            if (op == Modify && (flags & Message) == 0)
                return false;
            item = new Item { guid = guid };
            Items.Add(item);
        }
        item.owner = owner;
        item.pid = pid;
        item.id = id;
        if (op == Add)
        {
            item.version = 0;
            item.inactive = false;
        }
        if ((flags & Message) != 0)
            item.message = Marshal.ReadInt32(data, 24);
        if ((flags & Tip) != 0)
            item.tip = Marshal.PtrToStringUni(data + 32, Math.Min(128, (packet.length - 32) / 2))
                              .Split('\0')[0].Trim();
        if ((flags & State) != 0 && packet.length >= 296 && (Marshal.ReadInt32(data, 292) & 1) != 0)
            item.inactive = (Marshal.ReadInt32(data, 288) & 1) != 0;
        if ((flags & Icon) != 0)
        {
            // The sender owns HICON and may destroy it as soon as this call returns.
            H icon = (H)Marshal.ReadInt32(data, 28);
            if (icon == Z)
                item.image = null;
            else
            {
                try
                {
                    item.image = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    item.image.Freeze();
                }
                catch (ArgumentException) {}
                catch (System.ComponentModel.Win32Exception) {}
                catch (COMException) {}
            }
        }
        Changed = true;
        return true;
    }

    static H Receive(H h, int msg, H w, H l)
    {
        bool accepted = false;
        if (msg == CopyData && l != Z)
        {
            var packet = (Packet)Marshal.PtrToStructure(l, typeof(Packet));
            H data = packet.data;
            bool trayData = data != Z && packet.length >= 32 && Marshal.ReadInt32(data) == 0x34753423;
            if (trayData)
            {
                if (packet.type == (H)1)
                    accepted = Update(packet);
                if (packet.type == (H)3 && packet.length >= 40)
                {
                    // Shell_NotifyIconGetRect asks separately for origin and size.
                    Item item = Find((H)Marshal.ReadInt32(data, 16), Marshal.ReadInt32(data, 20),
                                     (Guid)Marshal.PtrToStructure(data + 24, typeof(Guid)));
                    if (item != null && !item.bounds.IsEmpty)
                    {
                        var r = item.bounds;
                        return Marshal.ReadInt32(data, 4) == 1 ? Pack(r.X, r.Y) : Pack(r.Width, r.Height);
                    }
                }
            }
            H result = Z;
            if (Explorer != Z)
                SendMessageTimeout(Explorer, msg, w, l, 2, 500, out result);
            if (trayData && packet.type == (H)1)
            {
                if (accepted)
                    return (H)1;
                if (Marshal.ReadInt32(data, 4) == Modify)
                    return Z;
            }
            return result;
        }
        if ((msg >= 0x400 && msg < 0xc000 || msg == 0x111) && Explorer != Z)
        {
            H result;
            SendMessageTimeout(Explorer, msg, w, l, 2, 500, out result);
            return result;
        }
        if (msg == 0x10)
            return Z;
        return DefWindowProc(h, msg, w, l);
    }
}
