# Music Apps source and packaging

The Windows bundle combines Spotify App Mod `v1.1.1`, Apple Music VI `v1.0`, YouTube Music for Darner `v1.1.2`, and ViceHook for Windows `v0.27.1`. All three apps can run together on the shared 3D in-game phone menu (`combined`), or individually (`spotify`, `apple`, `ytmusic`).

To avoid colliding with VODKA's `F5`–`F10` keys (including `F8` auto-center and `F6` cursor lock) or with each other, each app uses its own non-conflicting HUD shortcut when the phone is closed:
- **Spotify**: `Ctrl+F1` (`F1` or `R3` dismisses the sign-in guide)
- **Apple Music**: `Ctrl+F2` (or `L1 + R1 + D-pad Up`)
- **YouTube Music**: `Ctrl+F3`

Because all three car-radio modules share the custom `vi_radio` station slot, Combined mode uses `LARP_SPOTIFY_RADIO` and `LARP_APPLE_RADIO` to select which provider owns the car radio station while all three remain active on the in-game phone and HUD.

1. Check out [Spotify App Mod `v1.1.1`](https://github.com/LimPack1/Spotify-app-mod-GTVI/releases/tag/v1.1.1) and [Apple Music VI `v1.0`](https://github.com/maddenaims/Apple-Music-VI/releases/tag/v1.0). Apply `spotify-english.patch` and `apple-music-display.patch` to their respective checkouts. Build Spotify (`cargo build --release --locked`), Spotify's `vi_radio/asi` (`cargo build --release --locked`), and Apple Music's `ViceHook` (`cargo build --release --locked`).
2. Download `SpotifyAppMod-v1.1.1.zip`, [`AppleMusicVI-1.0.zip`](https://github.com/maddenaims/Apple-Music-VI/releases/tag/v1.0), `youtube-music-radio-and-phone-for_1797591770_856652.zip` (`1.1.2`), and [`ViceHook-0.27.1-windows-x64.zip`](https://github.com/0x000NULL/vicehook/releases/tag/v0.27.1). `tools/stage-music-apps.ps1` verifies their SHA-256 hashes and patches `yt_music.luau` from `F8` to `Ctrl+F3`.
3. Run `tools/stage-music-apps.ps1` before `tools/make-release.ps1`. Its output is `garuda_engine/music-apps/{combined,spotify,apple,ytmusic}` in the release staging folder.

The stage includes the respective license and attribution files for all third-party components.
