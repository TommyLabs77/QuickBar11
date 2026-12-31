[CmdletBinding()]
param(
    [string]$InnoCompiler,
    [switch]$PortableOnly
)
$ErrorActionPreference = 'Stop'
$version = '1.8.6'
Push-Location $PSScriptRoot
try {
    $framework = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $compiler = "$framework\csc.exe"
    New-Item -ItemType Directory -Force dist, obj | Out-Null
    $metadata = @"
using System.Reflection;
[assembly: AssemblyTitle("QuickBar 11")]
[assembly: AssemblyCompany("TommyLabs77")]
[assembly: AssemblyProduct("QuickBar 11")]
[assembly: AssemblyVersion("$version.0")]
[assembly: AssemblyFileVersion("$version.0")]
[assembly: AssemblyCopyright("Copyright (c) 2026 TommyLabs77")]
"@
    Set-Content obj\Version.cs -Value $metadata -Encoding UTF8
    & $compiler /nologo /target:winexe /optimize+ /define:GUARD /out:obj\restore.exe Shell.cs
    if ($LASTEXITCODE) { throw 'Could not compile the taskbar recovery helper.' }

    # Embed just the COM interfaces needed for native Windows tray menus.
    & $compiler /nologo /out:obj\ImportAutomation.exe tools\ImportAutomation.cs
    if ($LASTEXITCODE) { throw 'Could not compile the UI Automation importer.' }
    & .\obj\ImportAutomation.exe
    if ($LASTEXITCODE) { throw 'Could not read the Windows UI Automation type library.' }

    $references = @(
        'PresentationFramework', 'PresentationCore', 'WindowsBase', 'System.Xaml',
        'System.Windows.Forms', 'System.Drawing', 'UIAutomationClient', 'UIAutomationTypes',
        'Microsoft.VisualBasic', 'Microsoft.CSharp'
    ) | ForEach-Object { "/r:$_.dll" }
    $resources = @('/resource:obj\restore.exe,restore', '/resource:LICENSE,LICENSE')
    foreach ($lang in Get-ChildItem Languages\*.txt) {
        $resources += "/resource:$($lang.FullName),Languages.$($lang.BaseName)"
    }
    $sources = @('obj\Version.cs', 'QuickBar.cs', 'Layout.cs', 'Localization.cs',
                 'Shortcuts.cs', 'Shell.cs', 'Status.cs', 'Start.cs',
                 'Displays.cs', 'WindowTasks.cs', 'TaskMenu.cs', 'TrayHost.cs', 'SystemTray.cs')
    # Keep the assembly and installed filename stable across portable download renames.
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:obj\QuickBar11.exe /lib:"$framework\WPF" /link:obj\Autom.dll @references @resources @sources
    if ($LASTEXITCODE) { throw 'QuickBar compilation failed.' }

    $portable = 'dist\QuickBar11-Portable.exe'
    Copy-Item -LiteralPath 'obj\QuickBar11.exe' -Destination $portable -Force
    $files = @($portable)
    if (!$PortableOnly) {
        if (!$InnoCompiler) {
            $InnoCompiler = @(
                "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
                "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
                "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
            ) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
        }
        if (!$InnoCompiler) { throw 'Install Inno Setup 6 or pass -InnoCompiler with the path to ISCC.exe.' }
        & $InnoCompiler /Qp "/DAppVersion=$version" setup.iss
        if ($LASTEXITCODE) { throw 'Setup compilation failed.' }
        $files += 'dist\QuickBar11-Setup.exe'
    }
    Get-FileHash -Path $files -Algorithm SHA256 | ForEach-Object {
        '{0}  {1}' -f $_.Hash.ToLowerInvariant(), (Split-Path $_.Path -Leaf)
    } | Set-Content dist\SHA256SUMS.txt -Encoding Ascii
} finally {
    Pop-Location
}
