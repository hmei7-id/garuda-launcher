param(
    [Parameter(Mandatory = $true)][string]$SpotifyZip,
    [Parameter(Mandatory = $true)][string]$AppleZip,
    [Parameter(Mandatory = $true)][string]$ViceHookZip,
    [Parameter(Mandatory = $true)][string]$SpotifySource,
    [Parameter(Mandatory = $true)][string]$AppleSource,
    [Parameter(Mandatory = $true)][string]$YouTubeZip,
    [string]$SpotifyBuildDir = '',
    [string]$ViRadioBuildDir = '',
    [string]$AppleBuildDir = '',
    [string]$Destination = ''
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$destination = if ($Destination) { $Destination } else { Join-Path $repo 'release/Garuda-Launcher/garuda_engine/music-apps' }
if (Test-Path -LiteralPath $destination) { throw "Use a clean destination folder: $destination already exists" }

function Confirm-Archive([string]$Path, [string]$Expected) {
    if ((Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash -ne $Expected) {
        throw "Unexpected SHA-256 for $Path"
    }
}

Confirm-Archive $SpotifyZip '3990818CAFDA692D1D913B3D5011C13C6A21D806D894B8E7AB5DD3C1D284102E'
Confirm-Archive $AppleZip 'DBC58DD60FB78DC301BE13C59A12692F38964E49BA941EE09DED79E4A1D98C8C'
Confirm-Archive $ViceHookZip '37D386BA9FFE739C5CCCDFA72EB494AB686B62D46A0B8BBB6450A3E4CD57E15D'
Confirm-Archive $YouTubeZip 'F9A0313B801F192A11E28F950AB0954BC7352498AEEBBE0B9397D2519BEAA053'

$spotifyTarget = if ($SpotifyBuildDir) { $SpotifyBuildDir } else { Join-Path $SpotifySource 'target' }
$viRadioTarget = if ($ViRadioBuildDir) { $ViRadioBuildDir } else { Join-Path $SpotifySource 'vi_radio/asi/target' }
$appleTarget = if ($AppleBuildDir) { $AppleBuildDir } else { Join-Path $AppleSource 'ViceHook/target' }

$plugin = Join-Path $spotifyTarget 'release/spotify_phone.dll'
$viRadioPlugin = Join-Path $viRadioTarget 'release/vi_radio.dll'
$applePlugin = Join-Path $appleTarget 'release/apple_music_vi.dll'
$script = Join-Path $SpotifySource 'scripts/spotify_phone.luau'
$appleTileScript = Join-Path $SpotifySource 'scripts/apple_music_tile.luau'
$musicHubScript = Join-Path $SpotifySource 'scripts/music_hub.luau'
$appleIcon = Join-Path $AppleSource 'ViceHook/assets/icon.png'

if (!(Test-Path -LiteralPath $plugin -PathType Leaf) -or !(Test-Path -LiteralPath $script -PathType Leaf)) {
    throw "Build the patched Spotify source with cargo build --release --locked first (missing $plugin)."
}
if (!(Test-Path -LiteralPath $viRadioPlugin -PathType Leaf)) {
    throw "Build the patched Spotify vi_radio source with cargo build --release --locked first (missing $viRadioPlugin)."
}
if (!(Test-Path -LiteralPath $applePlugin -PathType Leaf)) {
    throw "Build the patched Apple Music source in ViceHook with cargo build --release --locked first (missing $applePlugin)."
}
if (!(Test-Path -LiteralPath $appleTileScript -PathType Leaf) -or !(Test-Path -LiteralPath $appleIcon -PathType Leaf)) {
    throw 'Missing shared Apple Music phone tile script or icon.'
}

function Patch-YtMusicLuau([string]$SrcPath, [string]$DstPath, [bool]$CombinedMode) {
    $utf8NoBom = New-Object Text.UTF8Encoding($false)
    $text = [IO.File]::ReadAllText($SrcPath, [Text.Encoding]::UTF8)
    $hubBlock = @"
local pendingHub = nil
vise.events.on("garuda:music-open", function(p)
    if type(p) == "table" then
        if p.app == "ytmusic" then pendingHub = "open"
        else pendingHub = "close" end
    end
end)
vise.events.on("garuda:music-close", function()
    pendingHub = "close"
end)
vise.on_tick(function(dt)
"@
    $text = $text.Replace('vise.on_tick(function(dt)', $hubBlock)
    $hotkeyCond = if ($CombinedMode) {
        'if pendingHub == "open" then pendingHub = nil if not visible then open(false) end elseif pendingHub == "close" then pendingHub = nil if visible and not onPhone then close() end end' + "`n" + '    if input.is_down("CTRL") and input.just_pressed("F3") then'
    } else {
        'if (input.is_down("CTRL") and input.just_pressed("F3")) or input.just_pressed("F8") then'
    }
    $text = $text.Replace('if input.just_pressed("F8") then', $hotkeyCond)
    $text = $text.Replace('(if tile then "phone" else "F8")', '(if tile then "phone" else "Ctrl+F3")')
    $text = $text.Replace('icon unavailable. F8 is still available.', 'icon unavailable. Ctrl+F3 is still available.')
    $text = $text.Replace('Space  Play / pause      F8  Close', 'Space  Play / pause      Ctrl+F3 / F8  Close')
    $text = $text.Replace('Open YT Music on the phone or press F8.', 'Open YT Music on the phone or press F8 / Ctrl+F3.')
    [IO.File]::WriteAllText($DstPath, $text, $utf8NoBom)
}

$work = Join-Path ([IO.Path]::GetTempPath()) ('garuda-music-release-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
try {
    Expand-Archive -LiteralPath $SpotifyZip -DestinationPath (Join-Path $work 'Spotify')
    Expand-Archive -LiteralPath $AppleZip -DestinationPath (Join-Path $work 'Apple')
    Expand-Archive -LiteralPath $ViceHookZip -DestinationPath (Join-Path $work 'ViceHook')
    Expand-Archive -LiteralPath $YouTubeZip -DestinationPath (Join-Path $work 'YouTube')

    $bundle = Join-Path $work 'music-apps'
    New-Item -ItemType Directory -Path $bundle | Out-Null

    # 1. Spotify standalone (Ctrl+F1, F1/R3 dismiss guide; no F8/F6 conflict)
    $spotify = Join-Path $bundle 'spotify'
    Copy-Item -LiteralPath (Join-Path $work 'Spotify/SpotifyAppMod/mod-files') -Destination $spotify -Recurse
    $renderer = Join-Path $spotify 'phone-display'
    New-Item -ItemType Directory -Path $renderer | Out-Null
    Copy-Item -LiteralPath (Join-Path $spotify 'plugins/spotify_phone.asi') -Destination (Join-Path $renderer 'PhoneDisplay.dll')
    Copy-Item -LiteralPath $plugin -Destination (Join-Path $spotify 'plugins/spotify_phone.asi') -Force
    Copy-Item -LiteralPath $viRadioPlugin -Destination (Join-Path $spotify 'plugins/vi_radio.asi') -Force
    Copy-Item -LiteralPath $script -Destination (Join-Path $spotify 'scripts/spotify_phone.luau') -Force

    # 2. Apple Music standalone (Ctrl+F2 or L1+R1+D-pad Up; no F8 conflict)
    $apple = Join-Path $bundle 'apple'
    Copy-Item -LiteralPath (Join-Path $work 'Apple/mods') -Destination $apple -Recurse
    Copy-Item -LiteralPath $applePlugin -Destination (Join-Path $apple 'AppleMusicVI.asi') -Force
    Copy-Item -LiteralPath (Join-Path $work 'Apple/licenses') -Destination (Join-Path $apple 'licenses') -Recurse
    Copy-Item -LiteralPath (Join-Path $work 'ViceHook/bin/ViceHook.dll') -Destination $apple
    Copy-Item -LiteralPath (Join-Path $work 'ViceHook/LICENSE') -Destination (Join-Path $apple 'licenses/ViceHook-0.27.1.txt')

    # 3. YouTube Music standalone (Ctrl+F3; no F8 conflict)
    $ytmusic = Join-Path $bundle 'ytmusic'
    Copy-Item -LiteralPath (Join-Path $work 'Spotify/SpotifyAppMod/mod-files') -Destination $ytmusic -Recurse
    Remove-Item -LiteralPath (Join-Path $ytmusic 'plugins/spotify_phone.asi') -Force
    Remove-Item -LiteralPath (Join-Path $ytmusic 'plugins/vi_radio.asi') -Force
    Remove-Item -LiteralPath (Join-Path $ytmusic 'plugins/vi_radio.toml') -Force
    Remove-Item -LiteralPath (Join-Path $ytmusic 'scripts/spotify_phone.luau') -Force
    Remove-Item -LiteralPath (Join-Path $ytmusic 'scripts/spotify_phone') -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $work 'YouTube/plugins/ytm_radio.asi') -Destination (Join-Path $ytmusic 'plugins/ytm_radio.asi') -Force
    Copy-Item -LiteralPath (Join-Path $work 'YouTube/plugins/ytm_radio.toml') -Destination (Join-Path $ytmusic 'plugins/ytm_radio.toml') -Force
    Copy-Item -LiteralPath (Join-Path $work 'YouTube/scripts/yt_music') -Destination (Join-Path $ytmusic 'scripts/yt_music') -Recurse -Force
    Patch-YtMusicLuau (Join-Path $work 'YouTube/scripts/yt_music.luau') (Join-Path $ytmusic 'scripts/yt_music.luau') $false
    Copy-Item -LiteralPath (Join-Path $work 'YouTube/README-EN.txt') -Destination (Join-Path $ytmusic 'scripts/yt_music/README-EN.txt') -Force

    # 4. Combined All-in-One (Spotify + Apple Music + YouTube Music on shared phone menu,
    #    F8 opens unified 3-player Music Hub picker; direct shortcuts Ctrl+F1/F2/F3;
    #    active car radio selected via GARUDA_SPOTIFY_RADIO / GARUDA_APPLE_RADIO).
    $combined = Join-Path $bundle 'combined'
    Copy-Item -LiteralPath $spotify -Destination $combined -Recurse
    # Merge Apple Music (ViceHook 0.27.1 + AppleMusicVI.asi + AppleMusicVI\ + shared VISE phone tile)
    Copy-Item -LiteralPath (Join-Path $apple 'ViceHook.dll') -Destination $combined -Force
    Copy-Item -LiteralPath (Join-Path $apple 'AppleMusicVI.asi') -Destination $combined -Force
    Copy-Item -LiteralPath (Join-Path $apple 'AppleMusicVI') -Destination (Join-Path $combined 'AppleMusicVI') -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $apple 'licenses') -Destination (Join-Path $combined 'licenses/apple-music') -Recurse -Force
    Copy-Item -LiteralPath $appleTileScript -Destination (Join-Path $combined 'scripts/apple_music_tile.luau') -Force
    Copy-Item -LiteralPath $musicHubScript -Destination (Join-Path $combined 'scripts/music_hub.luau') -Force
    $combinedAppleIconDir = Join-Path $combined 'scripts/apple_music'
    New-Item -ItemType Directory -Path $combinedAppleIconDir -Force | Out-Null
    Copy-Item -LiteralPath $appleIcon -Destination (Join-Path $combinedAppleIconDir 'icon.png') -Force
    # Merge YouTube Music (ytm_radio.asi + ytm_radio.toml + combined-mode yt_music.luau + yt_music\)
    Copy-Item -LiteralPath (Join-Path $ytmusic 'plugins/ytm_radio.asi') -Destination (Join-Path $combined 'plugins/ytm_radio.asi') -Force
    Copy-Item -LiteralPath (Join-Path $ytmusic 'plugins/ytm_radio.toml') -Destination (Join-Path $combined 'plugins/ytm_radio.toml') -Force
    Patch-YtMusicLuau (Join-Path $work 'YouTube/scripts/yt_music.luau') (Join-Path $combined 'scripts/yt_music.luau') $true
    Copy-Item -LiteralPath (Join-Path $ytmusic 'scripts/yt_music') -Destination (Join-Path $combined 'scripts/yt_music') -Recurse -Force

    Copy-Item -LiteralPath $bundle -Destination $destination -Recurse
    Write-Output "Music Apps (combined + spotify + apple + ytmusic) staged in $destination"
}
finally {
    if (Test-Path -LiteralPath $work) { Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue }
}
