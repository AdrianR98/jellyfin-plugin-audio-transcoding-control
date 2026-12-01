# Jellyfin Audio Transcoding Control

Manual audio policies for **Jellyfin Server/Web 10.11.11 (.NET 9)** and **12.4.0 (.NET 10)**. Release **v0.4.0** provides 0.4.0.0 and 0.4.0.1 respectively under the same plugin GUID. New installations are disabled. The user confirmed scoped Jellyfin-12 hardware acceptance on 2026-12-01; see [release and acceptance notes](docs/releases/v0.4.0.md).

## Install or update

Add this URL under Dashboard → Plugins → Repositories:

```text
https://raw.githubusercontent.com/AdrianR98/jellyfin-plugin-audio-transcoding-control/main/manifest.json
```

Install the published version and restart Jellyfin yourself when prompted. Open Audio Transcoding Control under Plugins in the sidebar. Back up this plugin's XML before upgrading. The catalog selects **0.4.0.0** for 10.11.11 and **0.4.0.1** for 12.4.0. Do not install a net10 package on 10.11.11. [Compatibility and acceptance](docs/releases/v0.4.0.md).

[Repository](https://github.com/AdrianR98/jellyfin-plugin-audio-transcoding-control) · [Published releases](https://github.com/AdrianR98/jellyfin-plugin-audio-transcoding-control/releases) · [Changelog](CHANGELOG.md)

## Audio rules

Rules match device AND user AND input criteria. Within each selection, entries use OR. The first enabled match wins; a safety bypass leaves native behavior in place without trying later rules. Empty selections never imply All. Stable rule IDs, priority and exact assignments remain authoritative.

Manually choose **AC3, E-AC3, AAC, Opus, MP3, FLAC, ALAC, PCM 16/24-bit, Vorbis, MP2**, or **Original audio / native passthrough**. One server registry controls options and validation. See [codec, channel, bitrate and transport limits](docs/codec-capabilities.md). DTS/TrueHD encoding is unavailable through the admitted native paths. Original audio leaves Jellyfin behavior unchanged; it does not force bitstream delivery or bypass client/permission restrictions.

Input codec/channel filters offer explicit All and multiple selections. Profiles such as DTS-HD MA or JOC use native stream metadata, never filenames. A generic codec selection includes its profiles; missing profile metadata cannot be invented. Unknown codecs/channels safely bypass encoding policies. Original/native with explicit All input scopes can retain native behavior for unknown codecs and channel counts beyond eight; explicit input selections remain restrictive.

Compatible target audio is always preferred unchanged when native direct-play/copy permissions allow it. Encoding cannot recreate Atmos, DTS:X or other object metadata. Lossless describes the encoder: downmixing, resampling, input quantization and native layout conversion are separate operations. No sample-rate/bit-depth override is offered beyond explicit PCM targets. ALAC is restricted to mono/stereo because the native 7.1 path changed layout in testing.

Cards start collapsed, expand in place and retain edits on close/switch. Actions use stable IDs and native named deletion confirmation. Disabled incomplete drafts and an empty rule list can be saved. Activation requires valid scopes and input filters. Upper/lower Save share validation and one request; failures retain edits. Device grouping/filtering and replacement suggestions remain presentation-only, require explicit reassignment confirmation and never modify credentials.

## Diagnostics and compatibility

**Enable Debug Logging** is the only diagnostic setting, off by default. Saving it on enables all plugin categories and Error/Warning/Information/Debug/Trace details for every rule. When off, optional output and detailed UI buffering stop; real plugin failures and critical configuration/interface initialization errors remain logged. Jellyfin/FFmpeg logging and global settings are unchanged. Suppressed Debug/Trace use native Information explicitly labeled with their original level when possible; stricter host filters can suppress them.

**Diagnostic Report → View Report / Copy Report** combines sanitized state, versions, counts and optional bounded UI events, including after failed loading. HTTP without Clipboard API support offers selectable text for manual copy. Tokens, raw user/device IDs, full URLs, media paths and raw exception messages are excluded. Native forwarding is bounded, authenticated and administrator-only. There is no external upload or separate log file.

**Compatibility** contains independent **Experimental Progressive MKV Timestamp Preservation**. Its saved value is retained; new installs default off. It only uses native CopyTimestamps on validated video-copy/audio-transcoding MKV requests. Stop the movie, save a change and open a **fresh playback session**: the native output key omits codec, audio index, seek offset and timestamp options. ATC does not rewrite native jobs/cache keys, reported positions, resume permissions or minimum resume thresholds. Timeline/resume was confirmed by the user on the documented Fire TV setup with native CopyTimestamps active; other setups remain unverified. See [M2.6](docs/m2.6.md) and [M3](docs/m3.0.md).

## Migration and rollback

Schema 2 → **schema 3** retains master, rule IDs/order/enabled state, exact scopes, AC3 limits, language and timestamp option. Old compatible-audio forced re-encoding is retired. Former mono/stereo preservation becomes internal **LegacyPreserveMonoStereo**, a first-match blocker that never falls through. Such migrated rules show a short explanation. Recreate a rule with general input filters if a different mono/stereo policy is intended.

Any old enabled detailed category or Debug/Trace level maps to global Debug on; ordinary Information without detailed categories maps off. Old per-rule gates are replaced by the global switch. Migration is idempotent. Updates also reject overwriting a stored future schema, even when the incoming request uses an older supported schema.

Disable a rule/master and Save to stop applying it to new requests. Uninstall through Dashboard → Plugins and restart yourself. Before rolling back from 0.3 to 0.2.6, stop Jellyfin and restore **only this plugin's pre-upgrade XML backup** (`plugins/configurations/Jellyfin.Plugin.AudioTranscodingControl.xml`) with the old version. Schema 3 is not understood by 0.2.6. Do not edit unrelated plugins or global server configuration.

## Limits and safety

Pinned server/API implementation; local unique video source and known track only. Unrelated users, credentials, devices, sessions, items and sources cannot inherit contexts. Current permissions/rules are rechecked. Video constraints and subtitles remain native; no video encoder or direct FFmpeg command manipulation is introduced.

New codecs need explicit original client offers; non-AC3 progressive targets require an offered MKV profile. Android TV's previously verified AC3 negotiation/streaming seam is retained. Synthetic offers do not prove Fire TV offers or plays every target. Certain same-codec re-encodes are unsafe in Jellyfin 10.11.11 and are bypassed when native copy is unavailable. Native permission-denied requests may still be served as original audio; ATC never grants permission.

All M3 runtime/browser work uses an isolated server. No productive installation, settings change or restart is performed.

## Build and checks

Release **v0.4.0** supports separate builds for pinned Jellyfin 10.11.11 (net9, assembly 0.4.0.0) and officially verified stable Jellyfin 12.4.0 (net10, assembly 0.4.0.1), from the same source. Use `./scripts/build-jellyfin12.ps1 -Test` for the local SDK/server preparation and 12-target tests, then `./scripts/package.ps1 -JellyfinPlatform 12 -OutputDirectory ./work/package12`. Existing build/test scripts default to 10.11.11; packaging accepts `-JellyfinPlatform 10`. No test server is started by the build scripts. Native icon, timestamp investigation, package hashes, manifest ordering and limits are documented in [M4 acceptance](docs/m4.0.md). The public catalog offers both target-specific builds under the existing GUID.

The portable download supplies a version-checked compile-time API reference under ignored `.local/`; it is not a required production environment or an additional installed server. No server is started by these commands:

```powershell
./scripts/prepare-test-server.ps1
./scripts/build.ps1 -VerifyDeterminism
./scripts/test.ps1
./scripts/package.ps1 -OutputDirectory ./work/package
```

SDK 9.0.201 and locked dependencies are retained. The release ZIP contains only the plugin DLL (including its embedded dashboard), LICENSE, THIRD-PARTY-NOTICES.md and package-manifest.json. It excludes Jellyfin core DLLs, test libraries and private configuration. MD5 is used by the Jellyfin catalog; a SHA256 sidecar is also supplied. ZIP reproducibility is checked in the same build environment.

Existing M1 controller/FFmpeg evidence is historical: [M1 verification](docs/m1-verification.md). Current checks and event definitions: [M2.2](docs/m2.2.md). No CI or browser testing framework is included.

## License

**GPL-3.0-only**, see [LICENSE](LICENSE) and [third-party notices](THIRD-PARTY-NOTICES.md). Host/framework and development dependencies are not bundled in the plugin ZIP. No DirectPlayForce code was copied.
