# M3 codec capabilities

Candidate 0.3.0.0, Jellyfin Server/Web **10.11.11**, FFmpeg **7.1.4-Jellyfin**, 2026-11-30. These are native server paths, not a receiver/client certification. The authoritative implementation is `Policy/CodecRegistry.cs`; the administrator-only capabilities API supplies the same limits to the dashboard.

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
- AC3/E-AC3 six-channel output requires at least 64 kbit/s in the registry. Vorbis minima are 32/48/96/256 kbit/s for 1/2/6/8 channels. MP2 permits exactly 128/256 kbit/s. Values are enumerated, not free text. Full per-channel lists: [registry](evidence/m30-registry.json). All **287 admitted bitrate/channel pairs** encoded a synthetic multichannel signal successfully; these tests are not subjective quality recommendations.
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

## Evidence and pinned implementation

- [156 raw codec/layout/mux trials](evidence/m30-raw-codecs.json), including rejected combinations.
- [287 admitted bitrate/channel cases](evidence/m30-bitrates.json).
- [11 native MKV encoder outputs](evidence/m30-native-mkv.json), [11 native HLS combinations](evidence/m30-native-hls.json).
- [Native command summaries](evidence/m30-native-commands.json), [video/RPU/HDR packet evidence](evidence/m30-bitstream.json), [lossless sample checks](evidence/m30-lossless.json).
- Server source: [EncodingHelper](https://github.com/jellyfin/jellyfin/blob/v10.11.11/MediaBrowser.Controller/MediaEncoding/EncodingHelper.cs), [StreamBuilder](https://github.com/jellyfin/jellyfin/blob/v10.11.11/MediaBrowser.Model/Dlna/StreamBuilder.cs), [StreamingHelpers](https://github.com/jellyfin/jellyfin/blob/v10.11.11/Jellyfin.Api/Helpers/StreamingHelpers.cs), [DynamicHlsController](https://github.com/jellyfin/jellyfin/blob/v10.11.11/Jellyfin.Api/Controllers/DynamicHlsController.cs), [EncoderValidator](https://github.com/jellyfin/jellyfin/blob/v10.11.11/MediaBrowser.MediaEncoding/Encoder/EncoderValidator.cs). Exact server commit: `1fbd8739292cce610231be93daf43368733edf63`.

Hardware compatibility, sound quality and immersive/HDR display behavior remain unverified for M3.
