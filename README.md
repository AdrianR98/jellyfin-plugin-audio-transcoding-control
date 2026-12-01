<img src="assets/atc.png" width="64" height="64" alt="Audio Transcoding Control icon">

# Audio Transcoding Control

[![Latest release](https://img.shields.io/github/v/release/AdrianR98/jellyfin-plugin-audio-transcoding-control)](https://github.com/AdrianR98/jellyfin-plugin-audio-transcoding-control/releases/latest)
[![License](https://img.shields.io/github/license/AdrianR98/jellyfin-plugin-audio-transcoding-control)](LICENSE)

Custom audio transcoding rules for Jellyfin, with device-specific and user-specific policies.

## Features

- Device- and user-specific audio policies.
- Ordered rules with input codec and channel filters.
- Manually selectable output codecs and compatible-audio preservation.
- Native Jellyfin video handling and playback permissions.
- Optional experimental progressive MKV timestamp preservation.
- Built-in diagnostics and an English/German interface.

## Compatibility

| Jellyfin Server and Web | Plugin version | Runtime |
|---|---|---|
| 10.11.11 | 0.4.0.0 | .NET 9 |
| 12.4.0 | 0.4.0.1 | .NET 10 |

The catalog selects the compatible package. Other Jellyfin versions are not certified. See the [codec and transport limits](docs/codec-capabilities.md) and [scoped hardware acceptance](docs/releases/v0.4.0.md).

## Installation

1. In Jellyfin, open **Dashboard → Plugins → Repositories** and add:

   ```text
   https://raw.githubusercontent.com/AdrianR98/jellyfin-plugin-audio-transcoding-control/main/manifest.json
   ```

2. Find **Audio Transcoding Control** in the catalog, install it and restart Jellyfin when prompted.
3. Open **Audio Transcoding Control** under Plugins in the dashboard sidebar.

Back up the plugin configuration before updating.

## Configuration

1. Add a rule and select its devices and users, or explicitly choose All.
2. Choose the output codec, channel/bitrate limits and input filters.
3. Enable the rule and **Enable audio policies**, then save.

New installations are disabled. The first enabled matching rule wins; empty selections never mean All. Compatible audio is preserved where native playback/copy permissions allow it. See the [configuration guide](docs/user-guide.md) for rule ordering, migration, diagnostics and rollback.

## Important limits

- Client capabilities, source audio and native user permissions determine which policies can apply. The plugin does not grant transcoding permissions or guarantee Direct Play.
- Jellyfin remains responsible for video and subtitles. Dolby Vision, HDR and every codec/device combination are not universally guaranteed.
- Encoding cannot recreate Atmos or DTS:X object metadata.
- **Timestamp Preservation is experimental and off by default.** After changing it, stop playback and start a fresh session. See the [compatibility guidance](docs/user-guide.md#diagnostics-and-compatibility).

## Documentation

[Documentation index](docs/README.md) · [Changelog](CHANGELOG.md) · [Roadmap](docs/roadmap.md)

## License

[GPL-3.0-only](LICENSE). See [third-party notices](THIRD-PARTY-NOTICES.md) for attribution and dependency information.
