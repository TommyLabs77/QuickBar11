using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using H = System.IntPtr;

partial class Bar
{
    [DllImport("kernel32")]
    static extern H OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32", CharSet = CharSet.Unicode)]
    static extern bool QueryFullProcessImageName(H process, int flags, StringBuilder path, ref int length);
    [DllImport("kernel32")]
    static extern bool CloseHandle(H h);
    [DllImport("user32")]
    static extern bool EnumChildWindows(H parent, Visit callback, H param);

    static string ProcessPath(int pid)
    {
        H process = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if (process == Z)
            return null;
        try
        {
            int length = 32768;
            var path = new StringBuilder(length);
            return QueryFullProcessImageName(process, 0, path, ref length) ? path.ToString() : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    static string ProgramPath(H h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        string path = ProcessPath(pid);
        if (!names.Equals(Path.GetFileName(path), "ApplicationFrameHost.exe"))
            return path;
        // The frame belongs to Windows. Resolve its hosted app instead.
        path = null;
        EnumChildWindows(h, delegate(H child, H unused) {
            int appPid;
            GetWindowThreadProcessId(child, out appPid);
            if (appPid != pid)
                path = ProcessPath(appPid);
            return path == null;
        }, Z);
        return path;
    }

    static string ProgramName(H h)
    {
        return Path.GetFileNameWithoutExtension(ProgramPath(h));
    }

    static string MenuLabel(string path, string fallback)
    {
        if (path == null)
            return fallback;
        try
        {
            string name = FileVersionInfo.GetVersionInfo(path).FileDescription;
            if (!string.IsNullOrWhiteSpace(name) && !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return name;
        }
        catch (IOException) {}
        catch (UnauthorizedAccessException) {}
        catch (System.ComponentModel.Win32Exception) {}
        return Path.GetFileNameWithoutExtension(path);
    }

    static bool LightMenu()
    {
        if (c.MenuTheme != "auto")
            return c.MenuTheme == "light";
        const string key = @"Themes\Personalize";
        return Preference(key, "SystemUsesLightTheme", Preference(key, "AppsUseLightTheme", 1)) != 0;
    }

    static void AttachTaskMenu(Button button, H h)
    {
        // Resolve the executable and system theme only when the menu is requested.
        button.ContextMenu = new ContextMenu();
        button.ContextMenuOpening += delegate {
            button.ContextMenu = TaskMenu(h, (string)button.ToolTip, LightMenu(),
                                          (Keyboard.Modifiers & ModifierKeys.Shift) != 0);
        };
    }

    static H WinampPlayer(H h)
    {
        const string playerClass = "Winamp v1.x";
        var cls = new StringBuilder(256);
        GetClassName(h, cls, cls.Capacity);
        if (names.Equals(cls.ToString(), playerClass))
            return h;
        // A modern skin can put its frame on the taskbar and hide the
        // player. Do not redirect dialogs or pick another running instance.
        if (!names.Equals(cls.ToString(), "BaseWindow_RootWnd") ||
            ((GetWindowLong(h, -20) & 0x40000) == 0 && (GetWindowLong(h, -16) & 0x20000) == 0))
            return Z;
        int pid;
        GetWindowThreadProcessId(h, out pid);
        H player = Z;
        EnumWindows(delegate(H candidate, H unused) {
            int other;
            GetWindowThreadProcessId(candidate, out other);
            if (other != pid || GetClassName(candidate, cls, cls.Capacity) == 0 ||
                !names.Equals(cls.ToString(), playerClass))
                return true;
            player = candidate;
            return false;
        }, Z);
        return player;
    }

    static void CloseTask(H h)
    {
        const int WM_COMMAND = 0x111, WINAMP_FILE_QUIT = 40001, WM_CLOSE = 0x10;
        H player = WinampPlayer(h);
        if (player != Z && PostMessage(player, WM_COMMAND, (H)WINAMP_FILE_QUIT, Z))
            return;
        PostMessage(h, WM_CLOSE, Z, Z);
    }

    static ContextMenu TaskMenu(H h, string title, bool light, bool extended)
    {
        var background = Paint(light ? "#FAFAFA" : "#252525");
        var foreground = Paint(light ? "#181818" : "#FFFFFF");
        var border = Paint(light ? "#C9C9C9" : "#555555");
        var frame = new FrameworkElementFactory(typeof(Border));
        frame.SetValue(Border.BackgroundProperty, background);
        frame.SetValue(Border.BorderBrushProperty, border);
        frame.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        frame.SetValue(Border.PaddingProperty, new Thickness(0, 4, 0, 4));
        frame.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
        var menu = new ContextMenu { MinWidth = 220, MaxWidth = 310, Background = background,
                                     Foreground = foreground, FontSize = 13,
                                     Template = new ControlTemplate(typeof(ContextMenu)) { VisualTree = frame } };
        var box = new FrameworkElementFactory(typeof(Border), "item");
        box.SetValue(Border.BackgroundProperty, Brushes.Transparent);
        box.SetValue(Border.PaddingProperty, new Thickness(12, 5, 16, 5));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.ContentSourceProperty, "Header");
        box.AppendChild(presenter);
        var template = new ControlTemplate(typeof(MenuItem)) { VisualTree = box };
        var hover = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, Paint(light ? "#E4E4E4" : "#434343"), "item"));
        template.Triggers.Add(hover);

        Action<string, string, Action> command = (label, glyph, action) =>
        {
            var row = new DockPanel();
            var icon = new Grid { Width = 20, Height = 18, Margin = new Thickness(0, 0, 10, 0) };
            if (glyph == null)
            {
                var image = LoadIcon(h, null, 16);
                image.Margin = new Thickness(0);
                icon.Children.Add(image);
            }
            else
                icon.Children.Add(new TextBlock { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"),
                                                  FontSize = 14, VerticalAlignment = VerticalAlignment.Center,
                                                  HorizontalAlignment = HorizontalAlignment.Center });
            row.Children.Add(icon);
            row.Children.Add(new TextBlock { Text = label, TextTrimming = TextTrimming.CharacterEllipsis,
                                             VerticalAlignment = VerticalAlignment.Center });
            var item = new MenuItem { Template = template, Header = row, Foreground = foreground,
                                      IsEnabled = action != null, Opacity = action == null ? 0.5 : 1 };
            AutomationProperties.SetName(item, label);
            item.Click += delegate {
                try
                {
                    if (IsWindow(h) && action != null)
                        action();
                }
                catch (Exception e)
                {
                    Error(e);
                }
            };
            menu.Items.Add(item);
        };

        string path = ProgramPath(h);
        command(MenuLabel(path, title), null, () => Activate(h));
        if (extended)
        {
            command(T("Activate"), "\uE8A7", () => Activate(h));
            command(T("Minimize"), "\uE921", () => RequestWindowCommand(h, SC_MINIMIZE));
            command(T("Maximize"), "\uE922", () => RequestWindowCommand(h, SC_MAXIMIZE));
            command(T("Restore"), "\uE923", () => RequestWindowCommand(h, SC_RESTORE));
        }
        bool available = path != null && File.Exists(path);
        command(T("OpenLocation"), "\uE8B7", available ? (Action)(() => OpenFileLocation(path)) : null);
        var line = new FrameworkElementFactory(typeof(Border));
        line.SetValue(Border.BackgroundProperty, border);
        line.SetValue(HeightProperty, 1.0);
        menu.Items.Add(new Separator { Margin = new Thickness(10, 4, 10, 4),
                                       Template = new ControlTemplate(typeof(Separator)) { VisualTree = line } });
        command(T("Close"), "\uE711", () => CloseTask(h));
        return menu;
    }
}
