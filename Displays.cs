using System;
using System.Linq;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

sealed class DisplayPlan
{
    public readonly string[] Targets;
    readonly int buttonMode;
    readonly string main;

    public DisplayPlan(string[] connected, string primary, bool enabled, int mode)
    {
        main = primary;
        Targets = enabled && connected.Length > 1 ? connected : new[] { primary };
        buttonMode = Targets.Length > 1 && (mode == 1 || mode == 2) ? mode : 0;
    }

    public static DisplayPlan FromWindows(string[] connected, string primary,
                                          Func<string, int, int> read, Func<bool> secondaryTaskbar)
    {
        if (connected.Length < 2)
            return new DisplayPlan(connected, primary, false, 0);
        int enabled = read("MMTaskbarEnabled", -1);
        bool multiple = enabled == -1 ? secondaryTaskbar() : enabled != 0;
        return new DisplayPlan(connected, primary, multiple, multiple ? read("MMTaskbarMode", 0) : 0);
    }

    public bool Shows(string bar, string monitor)
    {
        if (!Targets.Contains(bar))
            return false;
        if (buttonMode == 0 || (buttonMode == 1 && bar == main))
            return true;
        // Keep a window reachable if its monitor disappears between scans.
        return bar == (Targets.Contains(monitor) ? monitor : main);
    }

    public bool SameAs(DisplayPlan other)
    {
        return main == other.main && buttonMode == other.buttonMode && Targets.SequenceEqual(other.Targets);
    }
}

partial class Bar
{
    static DisplayPlan displays;

    static int Preference(string path, string name, int fallback)
    {
        try
        {
            int result;
            if (int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\" +
                                                               path, name, null)), out result))
                return result;
        }
        catch (UnauthorizedAccessException) {}
        catch (System.Security.SecurityException) {}
        catch (System.IO.IOException) {}
        return fallback;
    }

    static DisplayPlan ReadDisplays()
    {
        var screens = Forms.Screen.AllScreens;
        var primary = screens.FirstOrDefault(s => s.Primary) ?? screens[0];
        return DisplayPlan.FromWindows(screens.Select(s => s.DeviceName).ToArray(), primary.DeviceName,
            (key, fallback) => Preference(@"Explorer\Advanced", key, fallback), Shell.HasSecondaryTaskbar);
    }

    static bool DisplaySettingsChanged()
    {
        // Explorer can change its taskbar settings without WM_DISPLAYCHANGE.
        var screens = Forms.Screen.AllScreens;
        if (screens.Length == 1 && displays.Targets.Length == 1)
            return screens[0].DeviceName != displays.Targets[0];
        return !displays.SameAs(ReadDisplays());
    }
}
