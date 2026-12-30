# Run in a fresh Windows PowerShell STA process. Only touches disposable windows and files.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework,System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class SampleWindows {
    [DllImport("user32", CharSet = CharSet.Unicode)]
    public static extern IntPtr CreateWindowEx(int ex, string cls, string title, int style, int x, int y,
        int width, int height, IntPtr owner, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32")] public static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32")] public static extern bool IsWindow(IntPtr h);
}
"@
$root = Split-Path $PSScriptRoot
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$root\dist\QuickBar11-Portable.exe"))
$bar = $assembly.GetType('Bar', $true)
$flags = [Reflection.BindingFlags]'NonPublic,Static'
$config = $bar.GetField('c', $flags).GetValue($null)
$temp = New-Item -ItemType Directory -Path (Join-Path $root "obj\$([Guid]::NewGuid())")
$created = [Collections.Generic.List[IntPtr]]::new()
function New-Sample([string]$label, [int]$ex = 0, [IntPtr]$owner = [IntPtr]::Zero, [int]$cmd = 8) {
    $zero = [IntPtr]::Zero
    $handle = [SampleWindows]::CreateWindowEx($ex,'STATIC',$label,0xCF0000,60,60,260,90,$owner,$zero,$zero,$zero)
    if ($handle -eq $zero) { throw 'Could not create test window.' }
    $created.Add($handle)
    if ($cmd) { [void][SampleWindows]::ShowWindow($handle,$cmd) }
    return $handle
}
function Invoke-CommandItem($item) {
    $item.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
}
try {
    $bar.GetField('folder',$flags).SetValue($null, $temp.FullName)
    $bar.GetField('dir',$flags).SetValue($null, $temp.FullName)
    $bar.GetField('file',$flags).SetValue($null, "$temp\settings.xml")
    if ($bar.GetField('folder',$flags).GetValue($null) -ne $temp.FullName) { throw 'Test isolation failed.' }
    $one = New-Sample 'Window sample'
    $two = New-Sample 'Window sample' -cmd 7
    $hidden = New-Sample 'Owner' -cmd 0
    $owned = New-Sample 'Main' -owner $hidden
    $untitled = New-Sample ''
    $tool = New-Sample 'Tool' -ex 0x80
    $forced = New-Sample 'Explicit' -ex 0x08040000 -owner $one
    $scan = $bar.GetMethod('ScanWindows',$flags).Invoke($null,@($true))
    foreach ($h in $one,$two,$owned,$untitled,$forced) {
        $entry = @($scan | Where-Object handle -eq $h)
        if ($entry.Count -ne 1 -or !$entry[0].title -or !$entry[0].monitor -or
            $entry[0].minimized -ne ($h -eq $two)) { throw "Unexpected result for $h" }
    }
    if ($scan.handle -contains $tool -or $scan.handle -contains $hidden) { throw 'Helper window leaked.' }
    $menuMethod = $bar.GetMethod('TaskMenu',$flags)
    foreach ($language in 'en','nb') {
        $config.Language = $language
        $bar.GetMethod('ApplyLanguage',$flags).Invoke($null,$null)
        foreach ($light in $true,$false) {
            $config.MenuTheme = if ($light) { 'light' } else { 'dark' }
            if ($bar.GetMethod('LightMenu',$flags).Invoke($null,$null) -ne $light) { throw 'Wrong theme.' }
            $menu = $menuMethod.Invoke($null,@($two,'Window sample',$light,$false))
            if ($menu.Items.Count -ne 5 -or !$menu.Items[1].IsEnabled -or !$menu.Items[2].IsEnabled -or
                $menu.Items[3] -isnot [Windows.Controls.Separator]) { throw 'Missing task commands.' }
            foreach ($i in 1,2,4) {
                $key = @('','Pin','OpenLocation','','Close')[$i]
                $name = [Windows.Automation.AutomationProperties]::GetName($menu.Items[$i])
                if ($name -cne $bar.GetMethod('T',$flags).Invoke($null,@($key))) { throw "Wrong $key label" }
            }
            $menu.Measure([Windows.Size]::new(340,300))
            $menu.Arrange([Windows.Rect]::new($menu.DesiredSize))
            $menu.UpdateLayout()
            if ($menu.ActualHeight -gt 175 -or $menu.ActualHeight -lt 80) { throw "Menu size $($menu.ActualHeight)" }
        }
    }
    $extended = $menuMethod.Invoke($null,@($one,'Window sample',$false,$true))
    if ($extended.Items.Count -ne 9) { throw 'Extended commands missing.' }
    Invoke-CommandItem $menu.Items[1]
    Invoke-CommandItem $menu.Items[1]
    if ($config.Links.Count -ne 1 -or (Get-ChildItem -LiteralPath $temp.FullName -Filter '*.lnk' | Measure-Object).Count -ne 1) {
        throw 'Pinning failed or duplicated a shortcut.'
    }
    $path = $bar.GetMethod('ResolveTarget',$flags).Invoke($null,@($config.Links[0]))
    if ($path -ne (Get-Process -Id $PID).Path) { throw 'Incorrect shortcut target.' }
    $package = 'Example_1234567890123!App'
    $store = $bar.GetMethod('StoreLink',$flags)
    $link = $store.Invoke($null,@($path,$package))
    if ($link -eq $config.Links[0] -or $link -ne $store.Invoke($null,@($path,$package)) -or
        $bar.GetMethod('ResolveTarget',$flags).Invoke($null,@($link)) -ne $path) { throw 'Package location failed.' }
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($link)
    if ($shortcut.Arguments -ne "shell:AppsFolder\$package" -or
        $shortcut.TargetPath -ne "$env:windir\explorer.exe") { throw 'Incorrect packaged app launch.' }
    Invoke-CommandItem $menu.Items[4]
    [Windows.Forms.Application]::DoEvents()
    if ([SampleWindows]::IsWindow($two) -or ![SampleWindows]::IsWindow($one)) { throw 'Wrong close target.' }
    Write-Output 'Passed native window discovery, duplicate titles, minimized state, menu layout, pin and close.'
} finally {
    foreach ($handle in $created) { [void][SampleWindows]::DestroyWindow($handle) }
    foreach ($file in Get-ChildItem -LiteralPath $temp.FullName -File) { Remove-Item -LiteralPath $file.FullName }
    Remove-Item -LiteralPath $temp.FullName
}
