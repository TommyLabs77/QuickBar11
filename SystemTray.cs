using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Autom;
using H = System.IntPtr;

// Windows 11's own quick settings and clock are XAML controls, not NotifyIcons.
// Query the composition bridge directly, even while its parent taskbar is hidden.
sealed class SystemTray
{
    [DllImport("user32")]
    static extern H FindWindowEx(H parent, H after, string cls, string title);

    public sealed class Control
    {
        public string name, glyph, key;
        public bool notification, security, bluetooth;
        public BitmapSource image;
        public IUIAutomationElement element;

        public void Invoke(bool menu)
        {
            ThreadPool.QueueUserWorkItem(delegate {
                try
                {
                    if (menu)
                    {
                        // Complete the focus handoff before Explorer creates its transient menu.
                        try { element.SetFocus(); }
                        catch (COMException) {}
                        Thread.Sleep(80);
                        ((IUIAutomationElement3)element).ShowContextMenu();
                    }
                    else
                    {
                        var action = element.GetCurrentPattern(10000) as IUIAutomationInvokePattern;
                        if (action != null)
                            action.Invoke();
                    }
                }
                catch (COMException) {} // Explorer may have replaced the element.
                catch (InvalidCastException) {}
            });
        }
    }

    public readonly List<Control> icons = new List<Control>();
    public Control clock;
    public static SystemTray Current = new SystemTray();
    static bool reading;
    static DateTime next;

    public static void Poll(System.Windows.Threading.Dispatcher dispatcher)
    {
        H explorer = TrayHost.Explorer;
        if (reading || explorer == H.Zero || DateTime.UtcNow < next)
            return;
        reading = true;
        ThreadPool.QueueUserWorkItem(delegate {
            SystemTray snapshot = null;
            try { snapshot = Read(explorer); }
            catch (COMException) {}
            catch (InvalidCastException) {}
            catch (UnauthorizedAccessException) {}
            finally
            {
                dispatcher.BeginInvoke(new Action(delegate {
                    reading = false;
                    next = DateTime.UtcNow.AddSeconds(2);
                    if (snapshot != null && explorer == TrayHost.Explorer)
                    {
                        Current = snapshot;
                        TrayHost.Changed = true;
                    }
                }));
            }
        });
    }

    static SystemTray Read(H explorer)
    {
        H bridge = FindWindowEx(explorer, H.Zero, "Windows.UI.Composition.DesktopWindowContentBridge", null);
        var uia = new CUIAutomation8();
        var root = uia.ElementFromHandle(bridge == H.Zero ? explorer : bridge);
        if (root == null)
            return null;
        const int automationId = 30011;
        var condition = uia.CreateOrCondition(
            uia.CreatePropertyCondition(automationId, "SystemTrayIcon"),
            uia.CreatePropertyCondition(automationId, "NotifyItemIcon"));
        var buttons = root.FindAll(TreeScope.TreeScope_Descendants, condition);
        var tray = new SystemTray();
        int quick = 0;
        for (int i = 0; i < buttons.Length; i++)
        {
            var element = buttons.GetElement(i);
            string cls = element.CurrentClassName;
            string name = element.CurrentName;
            if (String.IsNullOrWhiteSpace(name) || cls.Contains("ShowDesktop") || cls.Contains("Chevron"))
                continue;
            var button = CreateControl(name);
            button.element = element;
            if (button.security)
            {
                var previous = tray.icons.Find(c => c.security);
                if (previous != null)
                {
                    if (IsSecurityProcessName(button.name))
                        continue;
                    tray.icons.Remove(previous);
                }
            }
            else if (button.bluetooth)
                button.notification = true;
            else if (element.CurrentAutomationId == "NotifyItemIcon" || IsNvidia(button.name))
            {
                button.notification = true;
                button.image = FindSnapshot(element.CurrentBoundingRectangle, button);
                if (button.image == null && IsNvidia(button.name))
                {
                    button.image = NvidiaProgramIcon();
                    button.glyph = "NV";
                }
            }
            else if (cls == "SystemTray.OmniButton" && name.Contains(":"))
            {
                tray.clock = button;
                continue;
            }
            else if (cls.Contains("AccentButton") || cls.Contains("OmniButton"))
            {
                // Network, sound, then power on devices with a battery.
                button.glyph = quick == 0 ? "\uE774" : quick == 1 ? "\uE767" : "\uE83F";
                quick++;
            }
            else if (cls.Contains("Language"))
                button.glyph = "\uE8C1";
            else if (cls.Contains("Microphone"))
                button.glyph = "\uE720";
            tray.icons.Add(button);
        }
        return buttons.Length == 0 ? null : tray;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Identifier
    {
        public int size;
        public H owner;
        public int id;
        public Guid guid;
    }
    [DllImport("shell32")]
    static extern int Shell_NotifyIconGetRect(ref Identifier icon, out tagRECT bounds);

    public static readonly Guid WindowsSecurity = new Guid("ba82e2dc-f405-47ad-b032-cf0faa0e3933");
    static readonly Lazy<BitmapSource> securityIcon = new Lazy<BitmapSource>(() =>
        ProgramIcon(Environment.SystemDirectory, "SecurityHealthSystray.exe"));

    static Control CreateControl(string name)
    {
        var button = new Control { name = name.Trim(), glyph = "\uE946" };
        if (IsBluetooth(button.name))
        {
            button.bluetooth = true;
            button.glyph = "\uE702";
        }
        else if (IsWindowsSecurity(button.name))
        {
            // Use a neutral shield while waiting for the actual status. A
            // cached security badge can describe a previous session.
            button.notification = button.security = true;
            button.image = securityIcon.Value;
            button.glyph = "\uEA18";
        }
        return button;
    }

    public static bool IsSecurityProcessName(string name)
    {
        return name.StartsWith("SecurityHealth", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("Security Health", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsWindowsSecurity(string name)
    {
        if (String.IsNullOrWhiteSpace(name))
            return false;
        string caption = name.Replace('\u00a0', ' ').Replace('\u2011', '-').Replace('\u200e', ' ').Trim();
        return IsSecurityProcessName(caption) ||
               caption.StartsWith("Windows Security", StringComparison.OrdinalIgnoreCase) ||
               caption.StartsWith("Windows Sikkerhet", StringComparison.OrdinalIgnoreCase) ||
               caption.StartsWith("Windows-sikkerhet", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsBluetooth(string name)
    {
        if (String.IsNullOrWhiteSpace(name) || name.IndexOf("Bluetooth", StringComparison.OrdinalIgnoreCase) < 0)
            return false;
        int end = name.IndexOfAny(new[] { '\r', '\n', ':' });
        string label = (end < 0 ? name : name.Substring(0, end)).Trim()
            .Replace('\u2011', '-').Replace('\u2010', '-').Replace('\u00a0', ' ');
        return label.Equals("Bluetooth", StringComparison.OrdinalIgnoreCase) ||
               label.Equals("Bluetooth-enheter", StringComparison.OrdinalIgnoreCase) ||
               label.Equals("Bluetooth enheter", StringComparison.OrdinalIgnoreCase) ||
               label.Equals("Bluetooth Devices", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsNvidia(string name)
    {
        return name.Equals("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("NVIDIA-", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("NVIDIA ", StringComparison.OrdinalIgnoreCase);
    }

    // Some apps (including NVIDIA Settings) use a numeric UID instead of a GUID.
    // Their Windows icon cache entries may also have a blank initial tooltip.
    static int NameMatch(string name, string tip, string path)
    {
        if (!String.IsNullOrWhiteSpace(tip) && name.Equals(tip.Trim(), StringComparison.OrdinalIgnoreCase))
            return 3;
        if (!IsNvidia(name) || String.IsNullOrEmpty(path))
            return 0;
        switch (path.Substring(path.LastIndexOf('\\') + 1).ToLowerInvariant())
        {
            case "nvcontainer.exe":
            case "nvtray.exe":
            case "nvcplui.exe":
            case "nvdisplay.container.exe":
                return 2;
            default:
                return path.IndexOf(@"\NVIDIA Corporation\", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0;
        }
    }

    static BitmapSource NvidiaProgramIcon()
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                                     @"NVIDIA Corporation\Control Panel Client");
        return ProgramIcon(folder, "nvcplui.exe", "nvtray.exe");
    }

    static BitmapSource ProgramIcon(string folder, params string[] files)
    {
        foreach (string file in files)
        {
            string path = Path.Combine(folder, file);
            if (!File.Exists(path))
                continue;
            try
            {
                using (var icon = System.Drawing.Icon.ExtractAssociatedIcon(path))
                {
                    if (icon == null)
                        continue;
                    var image = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                        icon.Handle, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    image.Freeze();
                    return image;
                }
            }
            catch (ArgumentException) {}
            catch (IOException) {}
            catch (UnauthorizedAccessException) {}
            catch (System.ComponentModel.Win32Exception) {}
            catch (COMException) {}
        }
        return null;
    }

    static BitmapSource DecodeSnapshot(byte[] data)
    {
        if (data == null || data.Length == 0)
            return null;
        try
        {
            using (var stream = new MemoryStream(data))
            {
                var image = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                image.Freeze();
                return image;
            }
        }
        catch (IOException) {}
        catch (NotSupportedException) {}
        catch (FormatException) {}
        catch (ArgumentException) {}
        catch (COMException) {}
        return null;
    }

    // The cache supplies artwork and identity only. Use the live UI Automation element for
    // visibility and both mouse actions, and prefer a confirmed icon rectangle.
    static BitmapSource FindSnapshot(tagRECT button, Control control)
    {
        BitmapSource best = null;
        int score = 0;
        try
        {
            using (var settings = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
            {
                if (settings == null)
                    return null;
                foreach (string key in settings.GetSubKeyNames())
                using (var entry = settings.OpenSubKey(key))
                {
                    if (entry == null)
                        continue;
                    var icon = new Identifier { size = Marshal.SizeOf(typeof(Identifier)) };
                    tagRECT rect;
                    bool exact = Guid.TryParse(entry.GetValue("IconGuid") as string, out icon.guid) &&
                        Shell_NotifyIconGetRect(ref icon, out rect) == 0 &&
                        rect.left == button.left && rect.right == button.right;
                    int match = exact ? 4 : NameMatch(control.name, entry.GetValue("InitialTooltip") as string,
                                                       entry.GetValue("ExecutablePath") as string);
                    if (match <= score)
                        continue;
                    var image = DecodeSnapshot(entry.GetValue("IconSnapshot") as byte[]);
                    if (image == null)
                        continue;
                    control.key = icon.guid != Guid.Empty ? icon.guid.ToString() : "shell:" + key;
                    if (exact)
                        return image;
                    score = match;
                    best = image;
                }
            }
        }
        catch (IOException) {}
        catch (UnauthorizedAccessException) {}
        return best;
    }
}
