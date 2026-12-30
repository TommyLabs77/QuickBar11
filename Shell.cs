using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using H = System.IntPtr;

static class Shell
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int l, t, r, b;
    }
    [DllImport("user32")]
    static extern H FindWindowEx(H parent, H after, string cls, string title);
    [DllImport("user32")]
    static extern bool ShowWindowAsync(H h, int cmd);
    [DllImport("user32")]
    static extern bool IsWindowVisible(H h);
    [DllImport("user32")]
    static extern bool GetWindowRect(H h, out Rect r);
    [DllImport("user32")]
    static extern int SetWindowRgn(H h, H region, bool redraw);
    [DllImport("gdi32")]
    static extern H CreateRectRgn(int l, int t, int r, int b);
    [DllImport("gdi32")]
    static extern bool DeleteObject(H h);
    [DllImport("user32")]
    static extern bool SetWindowPos(H h, H after, int x, int y, int w, int height, int flags);
    static H z = H.Zero;
    static IEnumerable<H> Trays()
    {
        foreach (string cls in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
        {
            H h = z;
            while ((h = FindWindowEx(z, h, cls, null)) != z)
                yield return h;
        }
    }
    // Remember the original preference across a logoff or a lost watchdog.
    public static void Align(bool start)
    {
        try
        {
            using (var backup = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\QuickBar1" +
                                                                                  @"1")) using (
                var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", true))
            {
                if (key == null)
                    return;
                const string name = "TaskbarAl", saved = "PreviousAlignment";
                object current = key.GetValue(name);
                object old = backup.GetValue(saved);
                if (start)
                {
                    if (current == null || object.Equals(current, 1))
                    {
                        backup.SetValue(saved, current == null ? -1 : 1);
                        key.SetValue(name, 0);
                    }
                }
                else if (old != null)
                {
                    if (object.Equals(current, 0))
                    {
                        if (object.Equals(old, -1))
                            key.DeleteValue(name, false);
                        else if (object.Equals(old, 1))
                            key.SetValue(name, 1);
                    }
                    backup.DeleteValue(saved, false);
                }
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (System.Security.SecurityException)
        {
        }
        catch (System.IO.IOException)
        {
        }
    }
    public static void Restore()
    {
        Align(false);
        foreach (H h in Trays())
        {
            SetWindowRgn(h, z, true);
            ShowWindowAsync(h, 8);
        }
    }
#if GUARD
    static void Main(string[] args)
    {
        if (args.Length != 2)
            return;
        using (var parent = Process.GetProcessById(int.Parse(args[0]))) using (
            var ready = EventWaitHandle.OpenExisting(args[1]))
        {
            if (parent.HasExited)
                return;
            try
            {
                Align(true);
                ready.Set();
                parent.WaitForExit();
            }
            finally
            {
                Restore();
            }
        }
    }
#else
    public static bool HasSecondaryTaskbar()
    {
        // QuickBar hides the native windows, so check existence instead of visibility.
        return FindWindowEx(z, z, "Shell_SecondaryTrayWnd", null) != z;
    }
    [DllImport("gdi32")]
    static extern int CombineRgn(H dest, H a, H b, int mode);
    public static void Cut(H h, int w, int ht, int right)
    {
        if (right <= 0)
        {
            SetWindowRgn(h, z, true);
            return;
        }
        H outer = CreateRectRgn(0, 0, w, ht), corner = CreateRectRgn(w - right, ht - height, w, ht);
        CombineRgn(outer, outer, corner, 4);
        DeleteObject(corner);
        if (SetWindowRgn(h, outer, true) == 0)
            DeleteObject(outer);
    }
    static H clipped;
    static int width, height;
    public static int Sync(bool always, bool reveal, bool force)
    {
        H main = FindWindowEx(z, z, "Shell_TrayWnd", null);
        int reserve = 0;
        foreach (H h in Trays())
        {
            bool show = reveal;
            if (h == main && always && !reveal)
            {
                Rect a, t;
                H area = FindWindowEx(h, z, "TrayNotifyWnd", null);
                if (area != z && GetWindowRect(h, out a) && GetWindowRect(area, out t) && t.l > a.l &&
                    t.l < a.r && t.r > t.l)
                {
                    int w = a.r - t.l, ht = a.b - a.t;
                    if (clipped != h || w != width || height != ht || force)
                    {
                        H region = CreateRectRgn(t.l - a.l, 0, a.r - a.l, ht);
                        if (region != z)
                        {
                            if (SetWindowRgn(h, region, true) != 0)
                            {
                                clipped = h;
                                width = w;
                                height = ht;
                            }
                            else
                                DeleteObject(region);
                        }
                    }
                    if (clipped == h)
                    {
                        reserve = width;
                        show = true;
                    }
                }
            }
            if (h == clipped && reserve == 0)
            {
                SetWindowRgn(h, z, true);
                clipped = z;
            }
            if (show != IsWindowVisible(h))
                ShowWindowAsync(h, show ? 8 : 0);
            if (show && force)
                SetWindowPos(h, (H)(-1), 0, 0, 0, 0, 19);
        }
        return reserve;
    }
#endif
}
