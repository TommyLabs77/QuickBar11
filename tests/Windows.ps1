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
    $three = New-Sample 'Window sample' -owner $one
    $hidden = New-Sample 'Owner' -cmd 0
    $owned = New-Sample 'Main' -owner $hidden
    $untitled = New-Sample ''
    $tool = New-Sample 'Tool' -ex 0x80
    $forced = New-Sample 'Explicit' -ex 0x08040000 -owner $one
    $scan = $bar.GetMethod('ScanWindows',$flags).Invoke($null,@($true))
    foreach ($h in $one,$two,$three,$owned,$untitled,$forced) {
        $entry = @($scan | Where-Object handle -eq $h)
        if ($entry.Count -ne 1 -or !$entry[0].title -or !$entry[0].monitor -or
            $entry[0].minimized -ne ($h -eq $two)) { throw "Unexpected result for $h" }
    }
    if ($scan.handle -contains $tool -or $scan.handle -contains $hidden) { throw 'Helper window leaked.' }
    # Exercise the real WPF button grid without registering another desktop appbar.
    $instance = [Reflection.BindingFlags]'NonPublic,Instance'
    $config.WindowRows = 2
    $config.Progress = $false
    $config.Locked = $true
    $bar.GetMethod('ApplyLanguage',$flags).Invoke($null,$null)
    $screen = [Windows.Forms.Screen]::PrimaryScreen
    $planType = $assembly.GetType('DisplayPlan',$true)
    $plan = [Activator]::CreateInstance($planType, @([string[]]@($screen.DeviceName,'Other'),$screen.DeviceName,$false,2))
    $bar.GetField('displays',$flags).SetValue($null,$plan)
    $sample = $bar.GetConstructors($instance)[0].Invoke(@($screen))
    $bars = $bar.GetField('bars',$flags).GetValue($null)
    $bars.Add($sample)
    $grid = $bar.GetField('tasks',$instance).GetValue($sample)
    $views = $bar.GetField('windows',$instance).GetValue($sample)
    $refresh = $bar.GetMethod('RefreshWindows',$flags)
    foreach ($cmd in 8,7,9) {
        [void][SampleWindows]::ShowWindow($three,$cmd)
        $refresh.Invoke($null,$null)
        if ($views[$three].state -eq 2 -xor ($cmd -eq 7)) { throw 'Incorrect minimize/restore state.' }
        $grid.Measure([Windows.Size]::new(630,56))
        $grid.Arrange([Windows.Rect]::new(0,0,630,56))
        $grid.UpdateLayout()
        $positions = foreach ($h in $one,$two,$three) {
            $button = $views[$h].button
            if (!$button -or !$grid.Children.Contains($button) -or $button.ActualWidth -le 0 -or
                $button.ActualHeight -le 0 -or $button.ToolTip -ne 'Window sample') { throw 'Missing window button.' }
            "$([Windows.Controls.Grid]::GetRow($button)),$([Windows.Controls.Grid]::GetColumn($button))"
        }
        if (($positions | Sort-Object -Unique).Count -ne 3) { throw 'Window buttons overlap.' }
    }
    $tray = $bar.GetField('icons',$instance).GetValue($sample)
    $labels = $bar.GetField('labels',$instance).GetValue($sample)
    $panel = $labels.Parent.Parent
    if ($labels.Children.Count -ne 3 -or $panel.Children[2] -ne $labels.Parent -or
        $panel.Children[3].ToolTip -ne $bar.GetMethod('T',$flags).Invoke($null,@('Notifications'))) {
        throw 'Clock or notification button misplaced.'
    }
    foreach ($size in 16,44) {
        $config.Size = $size
        foreach ($count in 1,6,11,64,150) {
            $tray.Children.Clear()
            foreach ($index in 1..$count) { [void]$tray.Children.Add([Windows.Controls.Button]::new()) }
            foreach ($rows in 1..6) {
                $bar.GetMethod('DisplayRows',$instance).Invoke($sample,@($rows))
                $height = ($rows+1)*[Math]::Max(28,$size+6)
                $expectedRows = [Math]::Min($count,[int][Math]::Floor($height/22))
                if ($tray.Rows -ne $expectedRows -or $tray.Columns -ne [Math]::Ceiling($count/$expectedRows) -or
                    $tray.Height -gt $height) { throw "Tray layout for $size DIP, $rows rows, $count icons" }
                $surface = $sample.Content
                $surface.Measure([Windows.Size]::new(800, $height+6))
                $surface.Arrange([Windows.Rect]::new(0,0,800,$height+6))
                $surface.UpdateLayout()
                foreach ($element in $tray.Children[0],$tray.Children[$count-1],$labels,$panel.Children[3]) {
                    $r = $element.TransformToAncestor($surface).TransformBounds([Windows.Rect]::new($element.RenderSize))
                    if ($r.Width -le 0 -or $r.Height -le 0 -or $r.Right -gt 800 -or $r.Bottom -gt $height+6) {
                        throw "Clipped tray control $r at $size DIP, $rows rows, $count icons"
                    }
                }
            }
        }
    }
    $config.Size = 16
    $bar.GetMethod('RefreshTray',$instance).Invoke($sample,$null)
    $bar.GetMethod('DisplayRows',$instance).Invoke($sample,@(2))
    Write-Output 'Passed compact tray layout, all bar heights, 1-150 icons, clock and notifications.'
    $bars.Remove($sample) | Out-Null
    $menuMethod = $bar.GetMethod('TaskMenu',$flags)
    foreach ($language in 'en','nb') {
        $config.Language = $language
        $bar.GetMethod('ApplyLanguage',$flags).Invoke($null,$null)
        foreach ($light in $true,$false) {
            $config.MenuTheme = if ($light) { 'light' } else { 'dark' }
            if ($bar.GetMethod('LightMenu',$flags).Invoke($null,$null) -ne $light) { throw 'Wrong theme.' }
            $menu = $menuMethod.Invoke($null,@($two,'Window sample',$light,$false))
            if ($menu.Items.Count -ne 4 -or !$menu.Items[1].IsEnabled -or
                $menu.Items[2] -isnot [Windows.Controls.Separator]) { throw 'Missing task commands.' }
            foreach ($i in 1,3) {
                $key = @('','OpenLocation','','Close')[$i]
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
    if ($extended.Items.Count -ne 8) { throw 'Extended commands missing.' }
    $add = $bar.GetMethod('AddLinks',$flags)
    $source = [string[]]@((Get-Process -Id $PID).Path)
    $add.Invoke($null,@($source,0))
    $add.Invoke($null,@($source,0))
    if ($config.Links.Count -ne 1) { throw 'Duplicate shortcut.' }
    $bar.GetMethod('RefreshLinks',$instance).Invoke($sample,$null)
    $icon = $bar.GetField('links',$instance).GetValue($sample).Children[0]
    $displayName = $bar.GetMethod('ShortcutName',$flags)
    foreach ($case in @(@('calc.exe.lnk','calc'),@('Editor.EXE (2).lnk','Editor (2)'),
                        @('Notes.txt.lnk','Notes'),@('Brave.lnk','Brave'),@('My app 2.0.lnk','My app 2.0'))) {
        if ($displayName.Invoke($null,@($case[0])) -cne $case[1]) { throw "Unexpected name for $case" }
    }
    $expectedName = [IO.Path]::GetFileNameWithoutExtension($source[0])
    if ($icon.ToolTip -cne $expectedName -or
        [Windows.Automation.AutomationProperties]::GetName($icon) -cne $expectedName -or
        !$icon.ContextMenu) { throw 'Unexpected shortcut tooltip or missing menu.' }
    $path = $bar.GetMethod('ResolveTarget',$flags).Invoke($null,@($config.Links[0]))
    if ($path -ne (Get-Process -Id $PID).Path) { throw 'Incorrect shortcut target.' }
    $package = 'Example_1234567890123!App'
    # Keep file-location support for shortcuts created by 1.7.0.
    $link = [string](Join-Path $temp.FullName 'My custom shortcut name 2.0.lnk')
    $shell = New-Object -ComObject WScript.Shell
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = "$env:windir\explorer.exe"
    $shortcut.Arguments = "shell:AppsFolder\$package"
    $shortcut.IconLocation = "$path,0"
    $shortcut.Description = 'Browse the web'
    $shortcut.Save()
    $config.Links.Add($link)
    $bar.GetMethod('RefreshLinks',$instance).Invoke($sample,$null)
    $icon = $bar.GetField('links',$instance).GetValue($sample).Children[1]
    if ($icon.ToolTip -cne 'My custom shortcut name 2.0' -or ![Windows.Controls.ToolTipService]::GetIsEnabled($icon)) {
        throw 'Expected the complete shortcut name without the path, extension or description.'
    }
    if ($bar.GetMethod('ResolveTarget',$flags).Invoke($null,@($link)) -ne $path) { throw 'Package location failed.' }
    $rename = $bar.GetMethod('RenameLink',$flags)
    $original = $config.Links[0]
    $hash = (Get-FileHash -LiteralPath $original).Hash
    foreach ($bad in ' ', '..\outside', 'CON', 'bad:name', 'My custom shortcut name 2.0') {
        try {
            $rename.Invoke($null,@($original,$bad))
            throw "Accepted invalid or duplicate name $bad"
        } catch [System.Management.Automation.MethodInvocationException] {
            if ($_.Exception.InnerException.GetType().Name -ne 'UserError') { throw }
        }
    }
    $bars.Add($sample)
    $rename.Invoke($null,@($original,'My new name 1.2'))
    $bar.GetMethod('SyncLinks',$flags).Invoke($null,$null)
    $renamed = $config.Links[0]
    $first = $bar.GetField('links',$instance).GetValue($sample).Children[0]
    if ($renamed -cne (Join-Path $temp.FullName 'My new name 1.2.lnk') -or $config.Links[1] -ne $link -or
        $first.ToolTip -cne 'My new name 1.2' -or (Get-FileHash -LiteralPath $renamed).Hash -ne $hash -or
        $first.ContextMenu.Items[1].Header -cne $bar.GetMethod('T',$flags).Invoke($null,@('Rename'))) {
        throw 'Rename changed shortcut contents, order or tooltip.'
    }
    $bars.Remove($sample) | Out-Null
    Invoke-CommandItem $menu.Items[3]
    [Windows.Forms.Application]::DoEvents()
    if ([SampleWindows]::IsWindow($two) -or ![SampleWindows]::IsWindow($one) -or ![SampleWindows]::IsWindow($three)) { throw 'Wrong close target.' }
    Write-Output 'Passed native window discovery, three distinct buttons with matching titles, minimized state, menu layout, shortcuts and close.'
} finally {
    foreach ($handle in $created) { [void][SampleWindows]::DestroyWindow($handle) }
    foreach ($file in Get-ChildItem -LiteralPath $temp.FullName -File) { Remove-Item -LiteralPath $file.FullName }
    Remove-Item -LiteralPath $temp.FullName
}
