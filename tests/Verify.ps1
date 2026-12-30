# Run in a fresh Windows PowerShell process after build.ps1. No desktop changes.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Add-Type -AssemblyName PresentationFramework
$binary = Join-Path $root 'dist\QuickBar11-Portable.exe'
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($binary))
$bar = $assembly.GetType('Bar', $true)
$flags = [Reflection.BindingFlags]'NonPublic,Static'
$tray = $assembly.GetType('SystemTray', $true)
$matchIcon = $tray.GetMethod('NameMatch', $flags)
foreach ($case in @(
    @('NVIDIA-innstillinger', '', 'nvcontainer.exe', 2),
    @('NVIDIA Settings', '', 'C:\Drivers\NVDisplay.Container.exe', 2),
    @('NVIDIA Innstillinger', '', '{folder}\NVIDIA Corporation\Control Panel Client\nvtray.exe', 2),
    @('NVIDIA Settings', 'NVIDIA Settings', 'nvcontainer.exe', 3),
    @('NVIDIA Settings', '', 'C:\Other\Other.exe', 0),
    @('Other app', '', 'C:\Drivers\nvcontainer.exe', 0),
    @('Other app', 'Other app', 'C:\Other\Other.exe', 3)
)) {
    if ($matchIcon.Invoke($null,$case[0..2]) -ne $case[3]) { throw "Wrong tray artwork match for $case" }
}
$decode = $tray.GetMethod('DecodeSnapshot', $flags)
if ($null -ne $decode.Invoke($null,(,[byte[]]@(1,2,3)))) { throw 'Invalid icon was accepted' }
$stream = [IO.MemoryStream]::new()
$encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
$bitmap = [Windows.Media.Imaging.BitmapSource]::Create(16,16,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,[byte[]]::new(1024),64)
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$encoder.Save($stream)
$image = $decode.Invoke($null,(,$stream.ToArray()))
$stream.Dispose()
if (!$image.IsFrozen -or $image.PixelWidth -ne 16) { throw 'Could not load cached artwork' }
Write-Output 'Passed tray artwork checks for numeric IDs, NVIDIA and invalid icon data.'
$resolve = $bar.GetMethod('ResolveLanguage', $flags)
$read = $bar.GetMethod('ReadStrings', $flags)
$english = $read.Invoke($null, @('en'))
$norwegian = $read.Invoke($null, @('nb'))

if (Compare-Object @($english.Keys) @($norwegian.Keys) -CaseSensitive) {
    throw 'Language resources have different keys.'
}
foreach ($key in $english.Keys) {
    if (!$english[$key].Trim() -or !$norwegian[$key].Trim()) {
        throw "Empty translation for $key"
    }
}
$source = (Get-ChildItem $root -Filter '*.cs' | Get-Content -Encoding UTF8) -join [Environment]::NewLine
foreach ($match in [regex]::Matches($source, '\bT\("(\w+)"\)')) {
    if (!$english.ContainsKey($match.Groups[1].Value)) { throw "Missing translation $match" }
}
foreach ($test in @('auto nb-NO nb','auto nn-NO nb','auto no nb','auto en-GB en',
                    'auto en-US en','auto es-ES en','auto ja-JP en','nb en-US nb','en nb-NO en')) {
    $preference, $culture, $expected = $test.Split(' ')
    $result = $resolve.Invoke($null, @($preference, [Globalization.CultureInfo]::GetCultureInfo($culture)))
    if ($result -cne $expected) { throw "Language selection failed for $test" }
}
foreach ($resource in 'restore','LICENSE','Languages.en','Languages.nb') {
    if ($assembly.GetManifestResourceNames() -cnotcontains $resource) { throw "Missing $resource" }
}
$serializer = [Xml.Serialization.XmlSerializer]::new($assembly.GetType('Config', $true))
$legacy = '<Config><Height>110</Height><Locked>true</Locked><Links><string>example.lnk</string></Links></Config>'
$config = $serializer.Deserialize([IO.StringReader]::new($legacy))
if ($config.Language -ne 'auto') { throw 'Old settings must default to automatic language selection.' }
$config.Language = 'en'
$writer = [IO.StringWriter]::new()
$serializer.Serialize($writer, $config)
$roundtrip = $serializer.Deserialize([IO.StringReader]::new($writer.ToString()))
if ($roundtrip.Height -ne 110 -or !$roundtrip.Locked -or $roundtrip.Links[0] -ne 'example.lnk' -or
    $roundtrip.Language -ne 'en') { throw 'Settings were lost during serialization.' }

$instance = [Reflection.BindingFlags]'NonPublic,Instance'
$init = $config.GetType().GetMethod('InitializeRows', $instance)
$setRows = $config.GetType().GetMethod('SetWindowRows', $instance)
$drag = $config.GetType().GetMethod('RowsAfterDrag', $instance)
foreach ($case in @('85 2', '90 2', '110 3', '190 6')) {
    $height, $expected = $case.Split(' ')
    $config.Height = [int]$height
    $config.WindowRows = 0
    $init.Invoke($config, $null)
    if ($config.WindowRows -ne [int]$expected) { throw "Height migration failed for $case" }
}
foreach ($icon in 16, 22, 32, 44) {
    $config.Size = $icon
    $pitch = [Math]::Max(28, $icon + 6)
    foreach ($n in 1..6) {
        $setRows.Invoke($config, @($n))
        if ($config.Height -ne (6 + ($n + 1) * $pitch) -or $config.Size -ne $icon) {
            throw "Inconsistent row height for $n rows and $icon DIP icons"
        }
        foreach ($movement in -8, -1, -0.5, -0.49, 0, 0.49, 0.5, 1, 8) {
            $distance = [double]$movement * $pitch
            $preview = $drag.Invoke($config, @($distance))
            $delta = if ($movement -ge 0.5) { [Math]::Ceiling($movement) }
                     elseif ($movement -le -0.5) { [Math]::Floor($movement) } else { 0 }
            $expected = [Math]::Max(1, [Math]::Min(6, [int]($n + $delta)))
            if ($preview -ne $expected -or $config.WindowRows -ne $n) {
                throw "Drag preview failed for $n rows and $distance DIP"
            }
        }
    }
}
$writer = [IO.StringWriter]::new()
$serializer.Serialize($writer, $config)
$restored = $serializer.Deserialize([IO.StringReader]::new($writer.ToString()))
$restored.Height = 90
$init.Invoke($restored, $null)
if ($restored.WindowRows -ne 6 -or $restored.Height -ne 356 -or !$restored.Locked) {
    throw 'Saved row count or lock state was lost.'
}
# Ignore the old overrides even on upgrades from an explicit choice.
foreach ($choice in 'all','primary','selected','windows') {
    $legacy = "<Config><All>false</All><DisplayMode>$choice</DisplayMode><SelectedDisplays><string>B</string></SelectedDisplays><MenuTheme>dark</MenuTheme><ShowTray>true</ShowTray><Locked>true</Locked></Config>"
    $config = $serializer.Deserialize([IO.StringReader]::new($legacy))
    $writer = [IO.StringWriter]::new()
    $serializer.Serialize($writer, $config)
    if ($writer.ToString() -match '<(All|DisplayMode|SelectedDisplays|ShowTray)\b' -or
        $config.MenuTheme -ne 'dark' -or !$config.Locked) { throw 'Incorrect settings migration.' }
}
$planType = $assembly.GetType('DisplayPlan', $true)
function Test-Displays($enabled, $mode, $expected, [string[]]$screens = @('B','A','C')) {
    $plan = [Activator]::CreateInstance($planType, @($screens, 'A', $enabled, $mode))
    $actual = foreach ($target in $plan.Targets) {
        $shown = foreach ($source in $screens) {
            if ($plan.Shows($target, $source)) { $source }
        }
        "$target=$($shown -join '')"
    }
    if (($actual -join ' ') -ne $expected) { throw "Routing $enabled/$mode gave $actual" }
    return $plan
}
foreach ($mode in 0,1,2) {
    $main = Test-Displays $false $mode 'A=BAC'
    $one = Test-Displays $true $mode 'A=A' @('A')
    if (!$main.Shows('A',$null) -or !$one.Shows('A',$null)) { throw 'Single bar lost a window.' }
}
$every = Test-Displays $true 0 'B=BAC A=BAC C=BAC'
$both = Test-Displays $true 1 'B=B A=BAC C=C'
$local = Test-Displays $true 2 'B=B A=A C=C'
if ($main.SameAs($every) -or $every.SameAs($both) -or $both.SameAs($local) -or
    $local.SameAs($main) -or !$main.SameAs($one)) { throw 'Live taskbar changes were missed.' }
if (!$local.Shows('A','disconnected')) { throw 'Missing window on disconnected monitor.' }

# Simulate live changes in Explorer without changing the user's registry or taskbar.
$values = @{}
$readWindows = [Func[string,int,int]]{
    param($key,$fallback)
    if ($values.ContainsKey($key)) { return $values[$key] }
    return $fallback
}
$secondary = [Func[bool]]{ return $true }
$readPlan = $planType.GetMethod('FromWindows')
foreach ($state in @(@(-1,0,$every),@(0,2,$main),@(1,2,$local),@(1,1,$both),@(1,0,$every),@(0,0,$main))) {
    $values.MMTaskbarEnabled = $state[0]
    $values.MMTaskbarMode = $state[1]
    $actual = $readPlan.Invoke($null,@([string[]]@('B','A','C'),'A',$readWindows,$secondary))
    if (!$actual.SameAs($state[2])) { throw "Windows taskbar change failed: $state" }
}

$order = [Activator]::CreateInstance($assembly.GetType('TaskOrder', $true))
$alive = [Func[IntPtr,bool]]{ param($handle) $true }
$handles = [IntPtr[]]@([IntPtr]1,[IntPtr]2)
$order.Update($handles, $alive)
$order.Move([IntPtr]2, 0, 3, $order.Slots($alive,3,2))
$order.Update($handles, $alive)
function Test-Order($expected, $columns = 3, $rows = 2) {
    $slots = $order.Slots($alive, $columns, $rows)
    $actual = ($slots.Keys | Sort-Object { $slots[$_] } | ForEach-Object { "$_=$($slots[$_])" }) -join ' '
    if ($actual -ne $expected) { throw "Wrong window order $actual (expected $expected)" }
}
Test-Order '2=0 1=1'
$order.Move([IntPtr]2, 3, 3, $order.Slots($alive,3,2))
Test-Order '1=0 2=3'
Test-Order '1=0 2=1' 3 1
$order.Update([IntPtr[]]@([IntPtr]3,[IntPtr]1,[IntPtr]2), $alive)
Test-Order '1=0 2=3 3=4'
$order.Move([IntPtr]2, 4, 3, $order.Slots($alive,3,2))
Test-Order '1=0 3=3 2=4'
$order.Move([IntPtr]2, 3, 3, $order.Slots($alive,3,2))
Test-Order '1=0 2=3 3=4'
$order.Move([IntPtr]3, 0, 3, $order.Slots($alive,3,2))
Test-Order '3=0 1=1 2=3'
Test-Order '3=0 1=1 2=2' 1 3
$order.Update([IntPtr[]]@([IntPtr]2,[IntPtr]3), [Func[IntPtr,bool]]{ param($h) $h -ne [IntPtr]1 })
Test-Order '3=0 2=3'

$candidate = $bar.GetMethod('TaskCandidate', $flags)
foreach ($case in @(
    @(0,0,$false,$false,$true,$false,$true),
    @(0,0,$false,$false,$false,$true,$true),
    @(0xC00000,0,$true,$false,$true,$false,$true),
    @(0xCF0000,0,$true,$true,$true,$false,$true),
    @(0xC80000,0,$true,$true,$true,$false,$false),
    @(0xC00000,0,$false,$false,$false,$false,$true),
    @(0,0x08040000,$true,$true,$true,$false,$true),
    @(0,0x80,$false,$false,$true,$false,$false),
    @(0,0,$true,$true,$true,$false,$false),
    @(0,0,$false,$false,$false,$false,$false)
)) {
    if ($candidate.Invoke($null, $case[0..5]) -ne $case[6]) { throw "Window filter failed for $case" }
}
Write-Output 'Passed display routing, task order, empty rows and window styles.'

foreach ($line in Get-Content (Join-Path $root 'dist\SHA256SUMS.txt')) {
    $hash, $name = $line -split '  '
    if ($hash -ne (Get-FileHash (Join-Path $root "dist\$name")).Hash) { throw "Hash mismatch for $name" }
}
Write-Output "Passed: $($english.Count) strings per language, language selection, resources, rows, settings and hashes."
