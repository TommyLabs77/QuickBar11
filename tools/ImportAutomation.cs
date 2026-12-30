using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

// The managed .NET Framework UIA client lacks IUIAutomationElement3.ShowContextMenu.
class ImportAutomation : ITypeLibImporterNotifySink
{
    [DllImport("oleaut32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void LoadTypeLib(string path, out ITypeLib library);

    public void ReportEvent(ImporterEventKind kind, int code, string message) {}
    public Assembly ResolveRef(object library) { return null; }

    static void Main()
    {
        ITypeLib library;
        LoadTypeLib(Path.Combine(Environment.SystemDirectory, "UIAutomationCore.dll"), out library);
        var output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Autom.dll");
        var assembly = new TypeLibConverter().ConvertTypeLibToAssembly(
            library, output, 0, new ImportAutomation(), null, null, null, null);
        assembly.Save(Path.GetFileName(output));
    }
}
