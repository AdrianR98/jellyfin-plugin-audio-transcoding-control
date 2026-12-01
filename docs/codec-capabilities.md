# Codec capabilities

ATC v0.4.0 uses the same guarded registry on Jellyfin 10.11.11 and 12.4.0. [CodecRegistry.cs](../src/Jellyfin.Plugin.AudioTranscodingControl/Policy/CodecRegistry.cs) is authoritative; the administrator capabilities API supplies these limits to the dashboard. Native server paths are not receiver/client certification.

| Manual target | Encoding channel caps | Quality | Progressive MKV | HLS TS | HLS fMP4 |
|---|---|---|---|---|---|
| Original audio | Native; no ATC cap | Native behavior | Native | Native | Native |
| AC3 | 1, 2, 6 | Bitrate, up to 640 kbit/s | Yes | Yes | Yes |
| E-AC3 | 1, 2, 6 | Bitrate, up to 640 kbit/s | Yes | Yes | Yes |
| AAC / native libfdk_aac | 1, 2, 6 | Bitrate, up to 640 kbit/s | Yes | Yes | Yes |
| Opus / libopus | 1, 2, 6, 8 | Bitrate, up to 640 kbit/s | Yes | No | Yes |
| MP3 / libmp3lame | 1, 2 | Bitrate, up to 256 kbit/s | Yes | Yes | Yes |
| FLAC | 1, 2, 6, 8 | Lossless encoder; no bitrate control | Yes | No | Yes |
| ALAC | 1, 2 | Lossless encoder; no bitrate control | Yes | No | Yes |
| PCM signed 16/24-bit LE | 1, 2, 6, 8 | Uncompressed; no bitrate control | Yes | No | No |
| Vorbis / libvorbis | 1, 2, 6, 8 | Bitrate, up to 640 kbit/s | Yes | No | No |
| MP2 | 1, 2 | Native fixed 128 kbit/s per channel | Yes | No | No |
| DTS / dca | Unavailable | Experimental encoder not enabled in the admitted native path | No | No | No |
| TrueHD | Unavailable | Experimental encoder not enabled in the admitted native path | No | No | No |

## Limits that matter

- Channel values are encoding ceilings, not upmix targets. The effective supported layout never exceeds source/request/client/rule limits. Native HLS upsizes 5→6 and 7→8 if asked for those layouts; ATC uses the next supported smaller encoding layout. Existing compatible native-copy bitstreams with 3/4/5/7 channels are preserved within their configured ceiling instead of needlessly entering an encoder.
- AC3/E-AC3 six-channel output requires at least 64 kbit/s in the registry. Vorbis minima are 32/48/96/256 kbit/s for 1/2/6/8 channels. MP2 permits exactly 128/256 kbit/s. Values are enumerated, not free text. Full per-channel lists: [registry](../src/Jellyfin.Plugin.AudioTranscodingControl/Policy/CodecRegistry.cs). Enumerated bitrate values are limits, not subjective quality recommendations.
- Native Jellyfin limits mono/stereo lossy output to 128 kbit/s per channel. Configured values above that remain ceilings; the native effective bitrate can be lower. Lossy bitrate settings are encoder target/mean rates, not a promise that every packet or observed peak is below the number. VBR auto-quality selection is not added.
- AAC is limited to six channels because the pinned native FDK path limits it, even though a standalone encoder can accept eight. ALAC multichannel is excluded: native 7.1 output became 7.1(wide) and decoded samples changed. Mono/stereo is admitted; downmixing multichannel input is still an explicit requested channel reduction, not bit-perfect preservation.
- FLAC/ALAC are lossless *encoders*. Native downmix, sample format conversion, resampling or source decoding can precede them. Only tested equal-layout FLAC and PCM24 output is claimed sample-identical here. PCM16 intentionally quantizes higher-depth input. PCM bit depth is encoded in the explicit target; there is no arbitrary native bit-depth/sample-rate override.
- Jellyfin `StreamingHelpers.GetStreamingState` can select a null codec for **same-codec re-encoding** of E-AC3, FLAC, ALAC, Vorbis, PCM or MP2 when audio copy is unavailable. ATC leaves the original request native in those cases; it neither claims conversion success nor substitutes a different policy target. A compatible source can still copy if native remux/copy permission allows it.
- Advanced native client conditions that cannot be safely projected into the progressive context are rejected. Lossless output cannot promise a client bitrate ceiling; such offers bypass. Non-AC3 progressive codecs require an explicit original MKV offer. No new client codec capability is invented.
- Missing optional client caps use bounded native defaults; explicitly malformed, empty, nonpositive or overflowing channel/bitrate caps reject the affected progressive codec offer. Rejected offers cannot regain permission through the retained-context fallback. The AC3 Android-TV HLS-negotiation/MKV seam is retained for valid or absent optional caps.
- Raw FFmpeg mux success alone does not admit a path. PCM/Vorbis fMP4 and MP2 TS can work in direct FFmpeg trials but are outside the admitted native video profile paths. FLAC/ALAC MPEG-TS exits successfully but probes as unrecognized/private data, not a supported native audio path.
- The native HLS helper adds its own experimental strict flag for Opus/fMP4; ATC adds no command flags. DTS/TrueHD are not consequently enabled: their encoder registration and the progressive native command remain unsuitable for this registry. No strict/encoder workaround is injected.

## Metadata and passthrough

Generic codec filters include their profile variants. Specific DTS-HD MA/HRA, DTS:X, E-AC3 JOC and TrueHD Atmos filters match only native `MediaStream.Codec/Profile` evidence. If Jellyfin reports merely `eac3`/`dts`/`truehd`, ATC cannot infer object metadata. Auro-3D has no verified dedicated classifier here. Titles and filenames are never evidence.

Original audio means **no ATC modification**. Native Jellyfin can direct-play, copy or choose another behavior according to its client offer and permissions. AC3/E-AC3/AAC/Opus encoding produces channel-based audio and does not recreate Atmos, DTS:X or Auro objects. Native copy can retain an existing bitstream; actual delivery/decoding needs a hardware test.

## Scope

Guarded native paths were checked during development; this is not exhaustive client/receiver or sound-quality certification. Current platform and user-confirmed hardware scope: [compatibility](compatibility.md).
