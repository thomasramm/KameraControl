# Nur fuer den laufenden Pixel-7-Emulator. Keine USB-Geraete ansprechen.
param([switch]$Reset)
$ErrorActionPreference = 'Stop'
$adb = @(
    "$env:ANDROID_HOME\platform-tools\adb.exe"
    "$env:ANDROID_SDK_ROOT\platform-tools\adb.exe"
    "${env:ProgramFiles(x86)}\Android\android-sdk\platform-tools\adb.exe"
    "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (!$adb) { $adb = (Get-Command adb.exe).Source }

$targets = @(foreach ($line in (& $adb devices)) {
    if ($line -match '^(emulator-\d+)\s+device$') {
        $serial = $Matches[1]
        if ((& $adb -s $serial emu avd name) -contains 'pixel_7_-_api_36_0') { $serial }
    }
})
if ($targets.Count -ne 1) { throw 'Bitte genau einen Pixel 7 API 36.0 starten.' }
function Invoke-PixelDisplay([string]$Property, [string]$Value) {
    $arguments = @('shell','wm',$Property)
    if ($Value) { $arguments += $Value }
    $result = & $adb -s $targets[0] @arguments
    if ($LASTEXITCODE -ne 0) { throw "Fehler bei wm $Property $Value" }
    $result
}
$size = @(Invoke-PixelDisplay size)
$density = @(Invoke-PixelDisplay density)
if ($size -notcontains 'Physical size: 1080x2400' -or $density -notcontains 'Physical density: 420') {
    throw 'Unerwartete Bildschirmkonfiguration.'
}
if (($size + $density) | Where-Object { $_ -like 'Override*' -and $_ -notin 'Override size: 720x1600','Override density: 280' }) {
    throw 'Andere benutzerdefinierte Aufloesung oder Dichte aktiv.'
}
if ($Reset) {
    Invoke-PixelDisplay size reset
    Invoke-PixelDisplay density reset
} else {
    Invoke-PixelDisplay size 720x1600
    Invoke-PixelDisplay density 280
}
Invoke-PixelDisplay size
Invoke-PixelDisplay density
