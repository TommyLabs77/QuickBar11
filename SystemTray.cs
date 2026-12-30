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
        public string name, glyph;
        public bool notification;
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
            var button = new Control { name = name.Trim(), element = element, glyph = "\uE946" };
            if (element.CurrentAutomationId == "NotifyItemIcon")
            {
                button.notification = true;
                // Windows Update can predate QuickBar and ignore TaskbarCreated.
                button.image = FindSnapshot(element.CurrentBoundingRectangle);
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

    // Use a cached picture only for a live, matching shell button. Never populate
    // the tray from registry history, which also includes closed applications.
    static BitmapSource FindSnapshot(tagRECT button)
    {
        try
        {
            using (var settings = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings"))
            {
                if (settings == null)
                    return null;
                foreach (string key in settings.GetSubKeyNames())
                using (var entry = settings.OpenSubKey(key))
                {
                    var icon = new Identifier { size = Marshal.SizeOf(typeof(Identifier)) };
                    tagRECT rect;
                    if (entry == null || !Guid.TryParse(entry.GetValue("IconGuid") as string, out icon.guid) ||
                        Shell_NotifyIconGetRect(ref icon, out rect) != 0 ||
                        rect.left != button.left || rect.right != button.right)
                        continue;
                    var data = entry.GetValue("IconSnapshot") as byte[];
                    if (data == null)
                        continue;
                    using (var stream = new MemoryStream(data))
                    {
                        var image = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                        image.Freeze();
                        return image;
                    }
                }
            }
        }
        catch (IOException) {}
        catch (NotSupportedException) {}
        catch (FormatException) {}
        catch (UnauthorizedAccessException) {}
        return null;
    }
}
