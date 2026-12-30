using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

public partial class Config
{
    public string DisplayMode;
    public List<string> SelectedDisplays = new List<string>();
    public string MenuTheme = "auto";

    internal void InitializeDisplays()
    {
        // Older versions defaulted to All=true. Respect an explicit primary-only choice.
        if (string.IsNullOrEmpty(DisplayMode))
            DisplayMode = All ? "windows" : "primary";
    }
}

sealed class DisplayPlan
{
    public readonly string[] Targets;
    readonly int buttonMode;
    readonly string main;

    public DisplayPlan(Config config, string[] connected, string primary, bool enabled, int mode)
    {
        bool follow = config.DisplayMode == "windows";
        if (config.DisplayMode == "selected")
            Targets = connected.Where(config.SelectedDisplays.Contains).ToArray();
        else if (config.DisplayMode == "all" || (follow && enabled))
            Targets = connected;
        if (Targets == null || Targets.Length == 0)
            Targets = new[] { primary };
        main = Targets.Contains(primary) ? primary : Targets[0];
        buttonMode = follow ? mode : 2;
    }

    public bool Shows(string bar, string monitor)
    {
        if (!Targets.Contains(bar))
            return false;
        if (Targets.Length == 1 || buttonMode == 0 || (buttonMode == 1 && bar == main))
            return true;
        // Keep windows on excluded monitors reachable from one of the selected bars.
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
    static readonly string[] displayModes = { "windows", "primary", "all", "selected" };
    static readonly string[] themes = { "auto", "light", "dark" };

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
        int enabled = 0, mode = 0;
        if (c.DisplayMode == "windows" && screens.Length > 1)
        {
            const string path = @"Explorer\Advanced";
            enabled = Preference(path, "MMTaskbarEnabled", -1);
            if (enabled == -1)
                enabled = Shell.HasSecondaryTaskbar() ? 1 : 0;
            mode = Preference(path, "MMTaskbarMode", 0);
        }
        return new DisplayPlan(c, screens.Select(s => s.DeviceName).ToArray(),
                               Forms.Screen.PrimaryScreen.DeviceName, enabled != 0, mode);
    }

    static bool DisplaySettingsChanged()
    {
        // Explorer can change its taskbar settings without WM_DISPLAYCHANGE.
        return c.DisplayMode == "windows" && Forms.Screen.AllScreens.Length > 1 &&
               !displays.SameAs(ReadDisplays());
    }

    static ComboBox Choice(StackPanel panel, string label, string[] options, int index)
    {
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 12, 0, 4) });
        var box = new ComboBox { ItemsSource = options, SelectedIndex = Math.Max(0, index),
                                 Padding = new Thickness(5) };
        AutomationProperties.SetName(box, label);
        panel.Children.Add(box);
        return box;
    }

    static Func<bool> DisplaySettings(StackPanel panel)
    {
        var theme = Choice(panel, T("MenuTheme"), new[] { T("Auto"), T("Light"), T("Dark") },
                           Array.IndexOf(themes, c.MenuTheme));
        var mode = Choice(panel, T("Displays"),
                          new[] { T("FollowWindows"), T("PrimaryOnly"), T("AllScreens"), T("SelectedOnly") },
                          Array.IndexOf(displayModes, c.DisplayMode));
        var list = new StackPanel { Margin = new Thickness(16, 0, 0, 0) };
        panel.Children.Add(list);
        var checks = new Dictionary<string, CheckBox>();
        foreach (var s in Forms.Screen.AllScreens)
        {
            string label = T("Display") + " " + s.DeviceName.Replace(@"\\.\DISPLAY", "") +
                           "  (" + s.Bounds.Width + " × " + s.Bounds.Height + ")" +
                           (s.Primary ? "  ·  " + T("Primary") : "");
            checks[s.DeviceName] = Check(list, label, c.SelectedDisplays.Count == 0
                                                          ? s.Primary : c.SelectedDisplays.Contains(s.DeviceName));
        }
        Action update = () => list.Visibility = mode.SelectedIndex == 3 ? Visibility.Visible : Visibility.Collapsed;
        mode.SelectionChanged += delegate { update(); };
        update();
        return delegate {
            var chosen = checks.Where(x => x.Value.IsChecked == true).Select(x => x.Key).ToList();
            if (mode.SelectedIndex == 3 && chosen.Count == 0)
            {
                MessageBox.Show(prefs, T("ChooseDisplay"));
                return false;
            }
            c.MenuTheme = themes[theme.SelectedIndex];
            c.DisplayMode = displayModes[mode.SelectedIndex];
            c.All = c.DisplayMode != "primary";
            if (c.DisplayMode == "selected")
            {
                chosen.AddRange(c.SelectedDisplays.Where(x => !checks.ContainsKey(x)));
                c.SelectedDisplays = chosen;
            }
            return true;
        };
    }
}
