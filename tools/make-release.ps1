# Builds the GitHub release assets of Garuda Launcher from release\Garuda-Launcher into dist\:
#   Garuda-Launcher-<ver>-win64.zip     full package (launcher, engine, mods, language)
#   Garuda-Launcher-<ver>-launcher.zip  small package: every file outside garuda_engine\ (launcher-only updates)
#   MANIFEST.txt                        SHA-256 of each package file (the updater picks the small zip with it)
#   SHA256SUMS.txt                      SHA-256 of the two zips and MANIFEST.txt
#   SHA256SUMS.txt.sig                  RSA-3072 / SHA-256 signature of SHA256SUMS.txt (base64)
# The private signing key never goes into the repository (default: %USERPROFILE%\.garuda-release\signing-key.xml).
# Launchers from 2026.12.19.4 on install only releases whose signature checks against the public key built into them.
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Key = (Join-Path $env:USERPROFILE '.garuda-release\signing-key.xml')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

$repo = Split-Path -Parent $PSScriptRoot
$pkg = Join-Path $repo 'release\Garuda-Launcher'
$dist = Join-Path $repo 'dist'
if (-not (Test-Path (Join-Path $pkg 'Garuda-Launcher.exe'))) { throw "no package in $pkg" }
if (-not (Test-Path $Key)) { throw "signing key not found: $Key" }

# README and CHANGELOG travel inside the package.
Copy-Item (Join-Path $repo 'README.md') $pkg -Force
Copy-Item (Join-Path $repo 'CHANGELOG.md') $pkg -Force

# Prepare the bundled mod for a new GitHub install. The updater preserves existing mod settings.
$garudaMod = Join-Path $pkg 'garuda_engine\bin\mods\GarudaMod.asi'
if (Test-Path -LiteralPath $garudaMod -PathType Leaf) {
    Move-Item -LiteralPath $garudaMod -Destination "$garudaMod.disabled" -Force
}
if (Test-Path -LiteralPath "$garudaMod.disabled" -PathType Leaf) {
    $modSettings = Join-Path $pkg 'garuda_engine\bin\mods\GarudaMod\settings.ini'
    $defaults = @(
        '# Garuda Mod release defaults. Change the language from Settings > Language.',
        'language=en-US'
    )
    [IO.File]::WriteAllLines($modSettings, $defaults, [Text.UTF8Encoding]::new($false))
}

New-Item -ItemType Directory -Force $dist | Out-Null
Get-ChildItem $dist -File | Where-Object { $_.Name -ne 'release-notes.md' } | Remove-Item -Force

$files = Get-ChildItem $pkg -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring($pkg.Length + 1).Replace('\', '/')
    # Older launchers may keep images in assets/ open while their updater runs.
    if ($rel.StartsWith('assets/', [StringComparison]::OrdinalIgnoreCase)) {
        $rel = 'launcher-assets/' + $rel.Substring('assets/'.Length)
    }
    [pscustomobject]@{ Full = $_.FullName; Rel = $rel }
} | Sort-Object Rel

function Get-Sha([string]$path) { (Get-FileHash -Algorithm SHA256 -LiteralPath $path).Hash.ToLowerInvariant() }

function New-Zip([string]$path, $entries) {
    $fs = [IO.File]::Open($path, 'Create')
    try {
        $zip = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($f in $entries) {
                [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $f.Full, 'Garuda-Launcher/' + $f.Rel, [IO.Compression.CompressionLevel]::Optimal) | Out-Null
            }
        } finally { $zip.Dispose() }
    } finally { $fs.Dispose() }
}

$utf8 = New-Object Text.UTF8Encoding($false)
$full = "Garuda-Launcher-$Version-win64.zip"
$small = "Garuda-Launcher-$Version-launcher.zip"
New-Zip (Join-Path $dist $full) $files
New-Zip (Join-Path $dist $small) ($files | Where-Object { -not $_.Rel.StartsWith('garuda_engine/') })

$manifest = ($files | ForEach-Object { "$(Get-Sha $_.Full)  $($_.Rel)" }) -join "`n"
[IO.File]::WriteAllText((Join-Path $dist 'MANIFEST.txt'), $manifest + "`n", $utf8)

$sums = (@($full, $small, 'MANIFEST.txt') | ForEach-Object { "$(Get-Sha (Join-Path $dist $_))  $_" }) -join "`n"
$sumsPath = Join-Path $dist 'SHA256SUMS.txt'
[IO.File]::WriteAllText($sumsPath, $sums + "`n", $utf8)

$changeLogPath = Join-Path $repo 'CHANGELOG.md'
$section = Select-String -LiteralPath $changeLogPath -Encoding UTF8 -Pattern ('^## \[' + [Regex]::Escape($Version) + '\]') | Select-Object -First 1
if (-not $section) { throw "CHANGELOG.md has no section for $Version" }
$lines = Get-Content -LiteralPath $changeLogPath -Encoding UTF8
$notes = for ($i = $section.LineNumber; $i -lt $lines.Count -and $lines[$i] -notmatch '^## '; $i++) { $lines[$i] }
$installGuide = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'release-install.md')).Replace('{{version}}', $Version)
$releaseNotes = "## What's new / Perubahan`n`n" + ($notes -join "`n").Trim() + "`n`n" + $installGuide
[IO.File]::WriteAllText((Join-Path $dist 'release-notes.md'), $releaseNotes, $utf8)

$rsa = New-Object Security.Cryptography.RSACryptoServiceProvider
try {
    $rsa.PersistKeyInCsp = $false
    $rsa.FromXmlString([IO.File]::ReadAllText($Key))
    $data = [IO.File]::ReadAllBytes($sumsPath)
    $sig = $rsa.SignData($data, 'SHA256')
    if (-not $rsa.VerifyData($data, 'SHA256', $sig)) { throw 'signature check failed' }
    [IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt.sig'), [Convert]::ToBase64String($sig) + "`n", $utf8)
} finally { $rsa.Dispose() }

Get-ChildItem $dist -File | ForEach-Object { '{0,-44} {1,12:N0} bytes' -f $_.Name, $_.Length }
"FILES=$($files.Count) SMALL_FILES=$(($files | Where-Object { -not $_.Rel.StartsWith('garuda_engine/') }).Count)"
