# Compatibility

Current release: [v0.4.0](https://github.com/AdrianR98/jellyfin-plugin-audio-transcoding-control/releases/tag/v0.4.0). The existing GUID and repository URL are unchanged.

| Jellyfin Server/Web | Plugin | Framework |
|---|---|---|
| 10.11.11 | 0.4.0.0 | net9.0 |
| 12.4.0 | 0.4.0.1 | net10.0 |

The native catalog filters by minimum targetAbi and descending numeric version. 10.11.11 excludes the net10 build; 12.4.0 selects the higher fourth component. This does not certify other server versions. Install the matching package; do not copy host DLLs into a plugin folder.

Windows native loading, configuration retention, dashboard/API integration and catalog selection were checked on both targets. The released source passed 104 automated tests per target, with no build warnings/errors. Published ZIPs and sidecars are retained unchanged on GitHub.

## Practical acceptance

On 2026-12-01 the user confirmed the scoped Windows/Jellyfin-12 setup: Fire TV Stick 4K Plus with Jellyfin Android TV, XGIMI Titan Noir Max and Sony STR-DH520. This is user-confirmed acceptance, not universal hardware certification.

Dolby Vision without a color cast on Dune Part One/Two, Dolby Vision with DTS-HD MA input on The Lord of the Rings, Dolby Digital 5.1 at the receiver, smooth playback, forward/back seeking, total duration/timeline, resume, track changes and SRT/PGS synchronization were confirmed. Complete Dolby Vision enhancement-layer processing and exhaustive Jellyfin-12 codec support are not claimed.

Native permissions, source/client capabilities and subtitles still govern playback. Audio encoding cannot reconstruct Atmos/DTS:X metadata. Timestamp Preservation remains experimental, independent and default off; start a fresh playback session after changing it. See [codec limits](codec-capabilities.md) and [timestamp findings](timestamp-investigation.md).
