param([string]$Out = '', [string]$Define = '')
$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetDirectoryName([System.IO.Path]::GetDirectoryName($PSScriptRoot))
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$wpf  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF'
$out  = if ($Out) { $Out } else { Join-Path $root 'Garuda-Launcher.exe' }
$ico  = Join-Path $PSScriptRoot 'assets\garuda-launcher.ico'

if (-not (Test-Path -LiteralPath $csc)) { throw "Missing csc.exe: $csc" }
if (-not (Test-Path -LiteralPath $ico)) { throw "Missing icon: $ico" }

$args = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    "/win32icon:$ico",
    "/out:$out",
    $(if ($Define) { "/define:$Define" } else { '/define:GARUDA_LOCAL' }),
    "/r:$wpf\PresentationFramework.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\WindowsBase.dll",
    '/r:System.Xaml.dll',
    '/r:System.Core.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.IO.Compression.dll',
    '/r:System.IO.Compression.FileSystem.dll',
    '/r:System.Management.dll',
    (Join-Path $PSScriptRoot 'Strings.cs'),
    (Join-Path $PSScriptRoot 'AutoTuneStrings.cs'),
    (Join-Path $PSScriptRoot 'Icons.cs'),
    (Join-Path $PSScriptRoot 'DriverCacheSync.cs'),
    (Join-Path $PSScriptRoot 'Core.cs'),
    (Join-Path $PSScriptRoot 'AmerBackend.cs'),
    (Join-Path $PSScriptRoot 'Diagnostics.cs'),
    (Join-Path $PSScriptRoot 'Gamepad.cs'),
    (Join-Path $PSScriptRoot 'ControllerCanvas.cs'),
    (Join-Path $PSScriptRoot 'DiagnosticsUi.cs'),
    (Join-Path $PSScriptRoot 'WhiskeyUi.cs'),
    (Join-Path $PSScriptRoot 'SaveGames.cs'),
    (Join-Path $PSScriptRoot 'SaveGamesUi.cs'),
    (Join-Path $PSScriptRoot 'AutoTune.cs'),
    (Join-Path $PSScriptRoot 'AutoTuneUi.cs'),
    (Join-Path $PSScriptRoot 'Updater.cs'),
    (Join-Path $PSScriptRoot 'UpdaterUi.cs'),
    (Join-Path $PSScriptRoot 'EngineCheck.cs'),
    (Join-Path $PSScriptRoot 'EngineCheckUi.cs'),
    (Join-Path $PSScriptRoot 'MainWindow.cs')
)

& $csc @args
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$fi = Get-Item -LiteralPath $out
$h  = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash
Write-Output ("BUILT_LAUNCHER={0} SIZE={1} SHA256={2}" -f $out, $fi.Length, $h)
