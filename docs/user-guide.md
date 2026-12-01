# Configuration and playback behavior

For ATC v0.4.0 on Jellyfin 10.11.11 and 12.4.0. [Documentation index](README.md).

## Audio rules

Rules match device AND user AND input criteria. Within each selection, entries use OR. The first enabled match wins; a safety bypass leaves native behavior in place without trying later rules. Empty selections never imply All. Stable rule IDs, priority and exact assignments remain authoritative.

Manually choose **AC3, E-AC3, AAC, Opus, MP3, FLAC, ALAC, PCM 16/24-bit, Vorbis, MP2**, or **Original audio / native passthrough**. One server registry controls options and validation. See [codec, channel, bitrate and transport limits](codec-capabilities.md). DTS/TrueHD encoding is unavailable through the admitted native paths. Original audio leaves Jellyfin behavior unchanged; it does not force bitstream delivery or bypass client/permission restrictions.

Input codec/channel filters offer explicit All and multiple selections. Profiles such as DTS-HD MA or JOC use native stream metadata, never filenames. A generic codec selection includes its profiles; missing profile metadata cannot be invented. Unknown codecs/channels safely bypass encoding policies. Original/native with explicit All input scopes can retain native behavior for unknown codecs and channel counts beyond eight; explicit input selections remain restrictive.

Compatible target audio is always preferred unchanged when native direct-play/copy permissions allow it. Encoding cannot recreate Atmos, DTS:X or other object metadata. Lossless describes the encoder: downmixing, resampling, input quantization and native layout conversion are separate operations. No sample-rate/bit-depth override is offered beyond explicit PCM targets. ALAC is restricted to mono/stereo because the native 7.1 path changed layout in testing.

Cards start collapsed, expand in place and retain edits on close/switch. Actions use stable IDs and native named deletion confirmation. Disabled incomplete drafts and an empty rule list can be saved. Activation requires valid scopes and input filters. Upper/lower Save share validation and one request; failures retain edits. Device grouping/filtering and replacement suggestions remain presentation-only, require explicit reassignment confirmation and never modify credentials.

## Diagnostics and compatibility

**Enable Debug Logging** is the only diagnostic setting, off by default. Saving it on enables all plugin categories and Error/Warning/Information/Debug/Trace details for every rule. When off, optional output and detailed UI buffering stop; real plugin failures and critical configuration/interface initialization errors remain logged. Jellyfin/FFmpeg logging and global settings are unchanged. Suppressed Debug/Trace use native Information explicitly labeled with their original level when possible; stricter host filters can suppress them.

**Diagnostic Report → View Report / Copy Report** combines sanitized state, versions, counts and optional bounded UI events, including after failed loading. HTTP without Clipboard API support offers selectable text for manual copy. Tokens, raw user/device IDs, full URLs, media paths and raw exception messages are excluded. Native forwarding is bounded, authenticated and administrator-only. There is no external upload or separate log file.

**Compatibility** contains independent **Experimental Progressive MKV Timestamp Preservation**. Its saved value is retained; new installs default off. It only uses native CopyTimestamps on validated video-copy/audio-transcoding MKV requests. Stop the movie, save a change and open a **fresh playback session**: the native output key omits codec, audio index, seek offset and timestamp options. ATC does not rewrite native jobs/cache keys, reported positions, resume permissions or minimum resume thresholds. Timeline/resume was confirmed by the user on the documented Fire TV setup with native CopyTimestamps active; other setups remain unverified. See [M2.6](m2.6.md) and [M3](m3.0.md).

## Migration and rollback

Schema 2 → **schema 3** retains master, rule IDs/order/enabled state, exact scopes, AC3 limits, language and timestamp option. Old compatible-audio forced re-encoding is retired. Former mono/stereo preservation becomes internal **LegacyPreserveMonoStereo**, a first-match blocker that never falls through. Such migrated rules show a short explanation. Recreate a rule with general input filters if a different mono/stereo policy is intended.

Any old enabled detailed category or Debug/Trace level maps to global Debug on; ordinary Information without detailed categories maps off. Old per-rule gates are replaced by the global switch. Migration is idempotent. Updates also reject overwriting a stored future schema, even when the incoming request uses an older supported schema.

Disable a rule/master and Save to stop applying it to new requests. Uninstall through Dashboard → Plugins and restart yourself. Before rolling back from schema 3 (0.3/0.4) to 0.2.6, stop Jellyfin and restore **only this plugin's pre-upgrade XML backup** (`plugins/configurations/Jellyfin.Plugin.AudioTranscodingControl.xml`) with the old version. Schema 3 is not understood by 0.2.6. Do not edit unrelated plugins or global server configuration.

## Limits and safety

Pinned server/API implementation; local unique video source and known track only. Unrelated users, credentials, devices, sessions, items and sources cannot inherit contexts. Current permissions/rules are rechecked. Video constraints and subtitles remain native; no video encoder or direct FFmpeg command manipulation is introduced.

New codecs need explicit original client offers; non-AC3 progressive targets require an offered MKV profile. Android TV's previously verified AC3 negotiation/streaming seam is retained. Synthetic offers do not prove Fire TV offers or plays every target. Certain same-codec re-encodes are unsafe in Jellyfin 10.11.11 and are bypassed when native copy is unavailable. Native permission-denied requests may still be served as original audio; ATC never grants permission.

M3 runtime/browser observations describe an isolated laboratory. Later user-confirmed production acceptance is documented in [v0.4.0](releases/v0.4.0.md).

