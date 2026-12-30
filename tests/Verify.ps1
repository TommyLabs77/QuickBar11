# Run in a fresh Windows PowerShell process after build.ps1. No desktop changes.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Add-Type -AssemblyName PresentationFramework
$binary = Join-Path $root 'dist\QuickBar11-Portable.exe'
$assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($binary))
$bar = $assembly.GetType('Bar', $true)
$flags = [Reflection.BindingFlags]'NonPublic,Static'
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
foreach ($line in Get-Content (Join-Path $root 'dist\SHA256SUMS.txt')) {
    $hash, $name = $line -split '  '
    if ($hash -ne (Get-FileHash (Join-Path $root "dist\$name")).Hash) { throw "Hash mismatch for $name" }
}
Write-Output "Passed: $($english.Count) strings per language, language selection, resources, settings and hashes."
