using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.VisualBasic.FileIO;
using H = System.IntPtr;

partial class Bar
{
    static readonly string folder = @"C:\QuickBar11-Snarveier";
    static readonly StringComparer names = StringComparer.OrdinalIgnoreCase;
    static bool IsShortcut(string p)
    {
        switch (Path.GetExtension(p).ToLowerInvariant())
        {
        case ".lnk":
        case ".url":
        case ".appref-ms":
            return true;
        default:
            return false;
        }
    }
    static bool Managed(string p)
    {
        return names.Equals(Path.GetDirectoryName(p), folder) && IsShortcut(p);
    }
    static void EnsureFolder()
    {
        if (!Directory.Exists(folder))
        {
            // Do not inherit write access for unrelated users from the root of C:.
            var acl = new DirectorySecurity();
            acl.SetAccessRuleProtection(true, false);
            using (var user = WindowsIdentity.GetCurrent())
            {
                foreach (var sid in new[] {
                             user.User, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                             new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)
                         })
                    acl.AddAccessRule(new FileSystemAccessRule(
                        sid, FileSystemRights.FullControl,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                        PropagationFlags.None, AccessControlType.Allow));
            }
            Directory.CreateDirectory(folder, acl);
        }
        if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
            throw new UserError(folder + T("FolderRequired"));
        using (File.Create(Path.Combine(folder, Guid.NewGuid() + ".tmp"), 4096, FileOptions.DeleteOnClose)) {}
    }

    // Read the base image index, then draw it without shell overlay flags.
    [DllImport("comctl32.dll")]
    static extern H ImageList_GetIcon(H list, int index, uint flags);
    static H ShortcutIcon(string path, int size)
    {
        const int SHGFI_SYSICONINDEX = 0x4000, SHGFI_SMALLICON = 1;
        Info info;
        H list = SHGetFileInfo(path, 0, out info, Marshal.SizeOf(typeof(Info)),
                               SHGFI_SYSICONINDEX | (size <= 16 ? SHGFI_SMALLICON : 0));
        return list == Z ? Z : ImageList_GetIcon(list, info.index, 1);
    }

    static T WithShortcut<T>(string path, Func<dynamic, T> action)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
        try
        {
            object link = shell.CreateShortcut(path);
            try
            {
                return action(link);
            }
            finally
            {
                Marshal.FinalReleaseComObject(link);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }
    const string appsFolder = @"shell:AppsFolder\";
    static bool ProgramLink(string path, string target, bool create)
    {
        return WithShortcut<bool>(path, link =>
                                        {
                                            // Shell-generated tracking data can differ even for identical
                                            // targets.
                                            if (!create)
                                                return names.Equals((string)link.TargetPath, target) &&
                                                       string.IsNullOrEmpty((string)link.Arguments);
                                            link.TargetPath = target;
                                            if (File.Exists(target))
                                                link.WorkingDirectory = Path.GetDirectoryName(target);
                                            link.Save();
                                            return true;
                                        });
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int SHParseDisplayName(string name, H context, out H item, uint attrs, H result);
    [DllImport("shell32.dll")]
    static extern int SHOpenFolderAndSelectItems(H item, uint count, H children, uint flags);

    static string ResolveTarget(string path)
    {
        var seen = new HashSet<string>(names);
        while (IsShortcut(path) && !Directory.Exists(path))
        {
            if (!seen.Add(path) || seen.Count > 32)
                throw new UserError(T("ShortcutLoop"));
            if (!File.Exists(path))
                throw new UserError(T("ShortcutMissing") + path);
            if (names.Equals(Path.GetExtension(path), ".appref-ms"))
                throw new UserError(T("AppReference"));
            string target;
            try
            {
                target = WithShortcut<string>(path, link => {
                    string exe = link.TargetPath;
                    if (names.Equals(Path.GetFileName(exe), "explorer.exe") &&
                        ((string)link.Arguments ?? "").StartsWith(appsFolder, StringComparison.OrdinalIgnoreCase))
                    {
                        string icon = link.IconLocation;
                        int end = icon.LastIndexOf(',');
                        if (end > 0)
                            return icon.Substring(0, end);
                    }
                    return exe;
                });
            }
            catch (COMException ex)
            {
                throw new UserError(T("ShortcutRead") + path, ex);
            }
            if (string.IsNullOrWhiteSpace(target))
                throw new UserError(T("ShortcutPath") + path);
            target = Environment.ExpandEnvironmentVariables(target);
            if (names.Equals(Path.GetExtension(path), ".url"))
            {
                Uri uri;
                if (!Uri.TryCreate(target, UriKind.Absolute, out uri) || !uri.IsFile)
                    throw new UserError(T("WebLink"));
                target = uri.LocalPath;
            }
            if (!Path.IsPathRooted(target) || Path.GetPathRoot(target).Length < 3)
                throw new UserError(T("InvalidTarget") + target);
            path = Path.GetFullPath(target);
        }
        if (!File.Exists(path) && !Directory.Exists(path))
            throw new UserError(T("TargetMissing") + path);
        return path;
    }
    static void OpenFileLocation(string path)
    {
        string target = ResolveTarget(path);
        // A single absolute item with zero children selects it in its parent folder.
        H item = H.Zero;
        try
        {
            Marshal.ThrowExceptionForHR(SHParseDisplayName(target, H.Zero, out item, 0, H.Zero));
            Marshal.ThrowExceptionForHR(SHOpenFolderAndSelectItems(item, 0, H.Zero, 0));
        }
        finally
        {
            Marshal.FreeCoTaskMem(item);
        }
    }
    static bool SameFile(string a, string b)
    {
        using (var left = File.OpenRead(a)) using (var right = File.OpenRead(b))
        {
            if (left.Length != right.Length)
                return false;
            int value;
            while ((value = left.ReadByte()) != -1)
                if (value != right.ReadByte())
                    return false;
            return true;
        }
    }
    static string StoreLink(string source)
    {
        source = Path.GetFullPath(source);
        if (Managed(source) && File.Exists(source))
            return source;
        bool copy = IsShortcut(source) && !Directory.Exists(source);
        string name = Path.GetFileName(source.TrimEnd('\\'));
        if (name.Length == 0)
            name = source.Substring(0, 1);
        string stem = copy ? Path.GetFileNameWithoutExtension(name) : name;
        string ext = copy ? Path.GetExtension(name) : ".lnk";
        // Publish a complete file without overwriting a same-named shortcut.
        string tmp = Path.Combine(folder, Guid.NewGuid() + (copy ? ".tmp" : ".lnk"));
        try
        {
            if (copy)
                File.Copy(source, tmp);
            for (int n = 1;; n++)
            {
                string path = Path.Combine(folder, stem + (n == 1 ? "" : " (" + n + ")") + ext);
                if (Directory.Exists(path))
                    continue;
                if (!File.Exists(path))
                {
                    if (!copy)
                        ProgramLink(tmp, source, true);
                    File.Move(tmp, path);
                    return path;
                }
                if (copy ? SameFile(tmp, path) : ProgramLink(path, source, false))
                    return path;
            }
        }
        finally
        {
            if (File.Exists(tmp))
            {
                File.SetAttributes(tmp, FileAttributes.Normal);
                File.Delete(tmp);
            }
        }
    }
    static void AddLinks(IEnumerable<string> sources, int index)
    {
        var errors = new List<string>();
        foreach (var source in sources)
        {
            try
            {
                string path = StoreLink(source);
                if (!c.Links.Contains(path, names))
                    c.Links.Insert(index++, path);
            }
            catch (Exception ex)
            {
                errors.Add(source + " – " + Explain(ex));
            }
        }
        Changed();
        if (errors.Count > 0)
            Error(new UserError(string.Join(Environment.NewLine, errors)));
    }
    static string ShortcutName(string path)
    {
        string name = Path.GetFileName(path);
        if (IsShortcut(name))
            name = Path.GetFileNameWithoutExtension(name);
        // StoreLink can produce names such as "editor.exe (2).lnk".
        var suffix = System.Text.RegularExpressions.Regex.Match(name, @" \(\d+\)$");
        string stem = name.Substring(0, name.Length - suffix.Length);
        string extension = Path.GetExtension(stem);
        if (extension.Length < 2 || extension.Length == stem.Length || char.IsDigit(extension[1]))
            return name;
        bool known = names.Equals(extension, ".exe");
        if (!known)
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.ClassesRoot.OpenSubKey(extension))
                    known = key != null;
            }
            catch (UnauthorizedAccessException) {}
            catch (System.Security.SecurityException) {}
            catch (IOException) {}
        }
        return known ? Path.GetFileNameWithoutExtension(stem) + suffix.Value : name;
    }
    static void RenameLink(string path, string name)
    {
        int index = c.Links.FindIndex(x => names.Equals(x, path));
        if (index < 0 || !Managed(path) || !File.Exists(path))
            throw new UserError(T("MissingFile"));
        name = name.Trim();
        if (name.Length == 0 || name.EndsWith(".") || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            System.Text.RegularExpressions.Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³]) *(?:\.|$)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            throw new UserError(T("InvalidName"));
        if (name == ShortcutName(path))
            return;
        string destination = Path.Combine(folder, name + Path.GetExtension(path));
        if (destination == path)
            return;
        if (!names.Equals(destination, path) && (File.Exists(destination) || Directory.Exists(destination)))
            throw new UserError(T("NameTaken"));
        File.Move(path, destination);
        c.Links[index] = destination;
        Changed();
    }
    static void RemoveLink(string path)
    {
        if (Managed(path) && File.Exists(path))
            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin,
                                  UICancelOption.ThrowException);
        c.Links.Remove(path);
        Changed();
    }
    static void MigrateLinks()
    {
        var errors = new List<string>();
        for (int i = 0; i < c.Links.Count; i++)
        {
            string source = c.Links[i];
            if (Managed(source))
                continue;
            try
            {
                c.Links[i] = StoreLink(source);
            }
            catch (Exception ex)
            {
                errors.Add(source + " – " + Explain(ex));
            }
        }
        SyncLinks();
        Save();
        if (errors.Count > 0)
            Error(new UserError(T("Migration") + string.Join("\n", errors)));
    }

    static FileSystemWatcher watcher;
    static readonly ConcurrentQueue<RenamedEventArgs> renames = new ConcurrentQueue<RenamedEventArgs>();
    static volatile bool dirty, reconnect;
    static void WatchFolder()
    {
        if (watcher != null)
            watcher.Dispose();
        watcher = new FileSystemWatcher(folder);
        watcher.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
        watcher.Created += FolderEvent;
        watcher.Deleted += FolderEvent;
        watcher.Changed += FolderEvent;
        watcher.Renamed += (s, e) =>
        {
            renames.Enqueue(e);
            dirty = true;
        };
        watcher.Error += (s, e) =>
        { reconnect = true; };
        watcher.EnableRaisingEvents = true;
    }
    static void FolderEvent(object sender, FileSystemEventArgs e)
    {
        if (IsShortcut(e.FullPath))
            dirty = true;
    }
    static void CheckFolder()
    {
        if (!dirty && !reconnect)
            return;
        try
        {
            if (reconnect)
            {
                reconnect = false;
                EnsureFolder();
                WatchFolder();
            }
            dirty = false;
            RenamedEventArgs move;
            while (renames.TryDequeue(out move))
            {
                int index = c.Links.FindIndex(x => names.Equals(x, move.OldFullPath));
                if (index >= 0 && Managed(move.FullPath))
                    c.Links[index] = move.FullPath;
            }
            SyncLinks();
            Changed();
        }
        catch (IOException)
        {
            reconnect = true;
        }
        catch (UnauthorizedAccessException)
        {
            reconnect = true;
        }
    }
    static void SyncLinks()
    {
        var files = new HashSet<string>(Directory.GetFiles(folder).Where(IsShortcut), names);
        // Failed migrations keep their original reference until the source becomes available.
        var ordered = c.Links.Where(x => !Managed(x) || files.Remove(x)).ToList();
        ordered.AddRange(files.OrderBy(x => x, names));
        c.Links = ordered;
    }
}
