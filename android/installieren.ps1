<#
.SYNOPSIS
    Installiert die gebaute Pugling-Hülle auf dem per USB verbundenen Handy (oder dem laufenden Emulator) und startet sie.

.DESCRIPTION
    Das Xiaomi-Handy lehnt `adb install` ab (INSTALL_FAILED_USER_RESTRICTED); die Datei aufs Gerät schieben und mit
    dessen eigenem Paketmanager installieren geht – derselbe Weg wie beim Turmspiel (game/tools/handy-installieren.ps1).

.PARAMETER Serial
    Seriennummer aus `adb devices`. Nur nötig, wenn mehr als ein Gerät verbunden ist.
#>
param([string]$Serial)

$ErrorActionPreference = 'Stop'
$sdk = if ($env:ANDROID_HOME) { $env:ANDROID_HOME } else { "${env:ProgramFiles(x86)}\Android\android-sdk" }
$adb = Join-Path $sdk 'platform-tools\adb.exe'
$apk = Join-Path $PSScriptRoot 'build\pugling.apk'
if (-not (Test-Path $apk)) { Write-Warning "Keine APK unter $apk – erst ./android/bauen.ps1."; return }
$device = if ($Serial) { @('-s', $Serial) } else { @() }

& $adb @device push $apk /data/local/tmp/pugling.apk
if ($LASTEXITCODE -ne 0) {
    Write-Warning 'Übertragen fehlgeschlagen: kein Gerät erreichbar, oder mehrere verbunden – dann -Serial angeben (adb devices).'
    return
}
& $adb @device shell pm install -r /data/local/tmp/pugling.apk
$installed = $LASTEXITCODE -eq 0
# Auch nach einer gescheiterten Installation bleibt keine Datei auf dem Handy liegen.
& $adb @device shell rm /data/local/tmp/pugling.apk
if (-not $installed) { Write-Warning 'Installation fehlgeschlagen.'; return }
& $adb @device shell monkey -p de.pugling.app -c android.intent.category.LAUNCHER 1 | Out-Null
'Pugling ist installiert und gestartet.'
