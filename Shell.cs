using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
using H = System.IntPtr;

static class Shell
{
    [DllImport("user32")]
    static extern H FindWindowEx(H parent, H after, string cls, string title);
    [DllImport("user32")]
    static extern bool ShowWindowAsync(H h, int cmd);
    [DllImport("user32")]
    static extern bool IsWindowVisible(H h);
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
            ShowWindowAsync(h, 8);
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
    public static void Hide()
    {
        foreach (H h in Trays())
            if (IsWindowVisible(h))
                ShowWindowAsync(h, 0);
    }
#endif
}
