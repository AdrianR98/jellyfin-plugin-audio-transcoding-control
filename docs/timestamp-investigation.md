# Progressive MKV timestamps

## Upstream report scope

Two distinct native mechanisms were isolated with Jellyfin 10.11.11 / FFmpeg 7.1.4-Jellyfin and Android TV 0.20.1. The server-side timestamp mismatch was also reproduced on Jellyfin 12.4.0 / FFmpeg 8.1.3. Keep these mechanisms separate when reporting upstream:

1. After input seeking, progressive MKV can expose a relative timeline for the remaining stream. The examined Android TV restart path replaces its MediaItem without retaining an absolute source offset and uses raw player position for UI/progress reports. The server persists that report; blindly adding StartTimeTicks to all reports is unsafe.
2. `EncodingHelper.GetAudioFilterParam` can emit `asetpts=PTS-{rounded absolute seek seconds}/TB` when a text subtitle is selected for Encode and progressive CopyTimestamps is false. `ShouldEncodeSubtitle` can be true even with video copy, so audio can be shifted again while video retains another timestamp domain. Native AAC and ATC AC3 both reproduced this mechanism; it is not an AC3 encoder-specific failure or proof that subtitles were actually burnt in.

Source anchors: [server 10.11.11 EncodingHelper](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/MediaBrowser.Controller/MediaEncoding/EncodingHelper.cs) and [examined Android TV revision](https://github.com/jellyfin/jellyfin-androidtv/tree/ddd51d00b290b8d3ba16662e42a55120a3ad0aab). Compare newer upstream revisions before filing a current-version report.

## Reproduction

Both standard-library scripts create synthetic media only; neither contacts a server or reads production movies:

```text
python scripts/reproduce-seek-pts.py
python scripts/verify-progressive-timestamps.py --ffmpeg <ffmpeg-path> --ffprobe <ffprobe-path>
```

The first requires FFmpeg/ffprobe on PATH and compares a five-second seek with/without the extra audio filter on a short MPEG4/EAC3 fixture. One recorded run increased the A/V start gap by exactly five seconds. It was retained from the investigation branch; an undefined variable in its printed gap expression was corrected. The second keeps the HEVC/EAC3 six-case reproduction, covering AAC/AC3, backward seek, filter removal and native timestamp flags. It uses a fresh output directory and refuses overwrite. No reproduction was rerun for repository cleanup.

For native confirmation, use fresh sessions with identical source/track/profile/permissions; compare zero start, resume, forward/back seek and subtitles Off versus text Encode. Capture StartTimeTicks, original runtime, actual CopyTimestamps/subtitle mode, FFmpeg arguments, packet PTS/DTS and client progress/stopped reports. Do not share tokens, authenticated URLs, private paths or raw identifiers.

| Recorded 12.4 case, seek 6 s | First audio PTS | First video PTS |
|---|---|---|
| Native AAC, option off | -0.043 s | 5.984 s |
| ATC AC3, option off | -0.005 s | 5.984 s |
| ATC AC3, option on | 6.011 s | 6.000 s |

Keyframe preroll, small negative encoder timestamps and B-frame PTS reordering are not themselves a seek-sized A/V-domain error. Repeated Matroska `Starting new cluster due to timestamp` warnings can reflect that separation; exit code 0 does not prove synchronized client playback. Live MKV duration may be absent until finalization. Direct FFmpeg reproductions establish a mechanism, not the complete native negotiation/player path.

## Current workaround and remaining questions

ATC's experimental, default-off option sets only native CopyTimestamps on the validated progressive MKV video-copy/audio-transcode path. Recorded native differences were `-copyts -avoid_negative_ts disabled -start_at_zero` and suppression of the text-burn audio filter. Video handling, native permissions and audio policy remain unchanged.

The native output/cache key does not include CopyTimestamps; changing seek/track/timestamp options within an existing session can reuse prior output. Stop the movie, save the setting and start a fresh session for every comparison. ATC does not rewrite job/cache keys, remove FFmpeg filters directly, re-encode video or adjust reported positions.

The user confirmed seeking, timeline, resume and subtitle synchronization in the scoped Jellyfin-12 setup described in [compatibility](compatibility.md). This does not establish universal client behavior or resolve the upstream mechanisms. An upstream report should attach fresh sanitized native evidence, distinguish subtitle-filter and player-offset behavior, and document session/cache controls. Audio-only HLS with video copy remains an unimplemented alternative, not a fallback silently enabled by this plugin.
