# M2.6 investigation: progressive MKV audio timestamps after seeking

**Status:** evidence and reproduction only; **no fix**, plugin binary, media, production server, playback configuration, or permissions changed. This investigation branch is intentionally separate from release/main.

## Reproduced production symptom (sanitized)

Jellyfin Server 10.11.11 / Android TV 0.20.1, video copy of 4K HEVC Dolby Vision 8.1 + HDR10+, EAC3 5.1 converted to AC3 5.1 / 640 kbit/s, progressive MKV. User observed image freezing or stream termination after seek while audio sometimes continues.

Production FFmpeg commands after seeking contain:
- At 00:01:48.033: `-ss 00:01:48.033 ... -codec:v:0 copy ... -codec:a:0 ac3 ... -af "asetpts=PTS-108/TB"`.
- At 00:02:21.398: `-ss 00:02:21.398 ... -codec:v:0 copy ... -codec:a:0 ac3 ... -af "asetpts=PTS-141/TB"`.
- At 00:04:32.893: `-ss 00:04:32.893 ... -codec:v:0 copy ... -codec:a:0 ac3 ... -af "asetpts=PTS-273/TB"`.
- At 00:00:00: `-af "asetpts=PTS-0/TB"`.

The three seek jobs show repeated `Starting new cluster due to timestamp` muxer logs; some progress counters report negative output time (at 00:02:21: `time=-00:00:44.33`; at 00:04:32: `time=-00:02:02.86`). The zero-offset job lacks that persistent cluster-warning pattern. Completed jobs may exit with code 0, which does **not** demonstrate usable player timestamps.

The corresponding ATC log records credential/context checks and successful scoped progressive AC3 policy application. The action filter changes only `audioCodec`, bitrate, channel limits and audio-copy allowance; it does **not** set `-ss`, `-af`, subtitle method, subtitle index, timestamps or video options.

## Exact upstream mechanism

[Jellyfin 10.11.11 source (pinned upstream commit): EncodingHelper.GetAudioFilterParam](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/MediaBrowser.Controller/MediaEncoding/EncodingHelper.cs)

It adds `asetpts=PTS-{round(StartTimeTicks seconds)}/TB` when ALL are true:
1. `SubtitleStream` exists and `IsTextSubtitleStream` is true.
2. `ShouldEncodeSubtitle(state)` is true.
3. `!(state.CopyTimestamps || state.TranscodingType != Progressive)`.

The same helper defines `ShouldEncodeSubtitle(state)` to include `SubtitleDeliveryMethod == Encode`, independent of whether `OutputVideoCodec == copy`. Thus a text subtitle marked for encoding can trigger the **audio-only** timestamp filter even if the video output is copied. The resulting FFmpeg stream command maps only video/audio, not subtitles; do not assume a subtitle is actually burnt into copied video.

The condition is upstream Jellyfin logic, not ATC-supplied filter logic. In the observed ATC path this logic is reached because ATC keeps the native progressive video-copy pipeline and changes its audio parameters. Whether native Jellyfin alone reaches precisely the same path for this client still requires a controlled A/B test.

## Isolated FFmpeg/ffprobe reproduction

Run `python scripts/reproduce-seek-pts.py` with FFmpeg/ffprobe installed. Python standard library only; temporary synthetic MPEG4 video + EAC3 audio, 16 seconds. No Jellyfin instance, private files, network calls or client required.

One observed FFmpeg run:

| FFmpeg mode | First video PTS | First audio PTS | Video-audio start difference |
| --- | ---: | ---: | ---: |
| `-ss 5 -c:v copy -c:a ac3` | 0.000 s | 0.990 s | -0.990 s |
| Same with `-af asetpts=PTS-5/TB` | 4.005 s | -0.005 s | +4.010 s |
| **Additional offset from `asetpts`** | | | **+5.000 s** |

This mechanically establishes a large A/V timeline shift, not its impact on every real Fire TV session. Packet observations depend on source GOP/timestamps/FFmpeg build; it is a focused *mechanism* demonstration rather than full native server E2E or proof of exact cause of client freeze.

## Minimal remaining differentiation

1. Same source, same Fire TV, fresh playback; seek with subtitles **Off** vs selected text subtitle (if exposed), record observed playback/receiver result and sanitized FFmpeg `-af` presence. Do not make any permanent permission change.
2. A/B ATC master enabled/disabled with identical client settings. Compare native video-copy/audio-transcode stream selection; **do not** assume that disabling ATC eliminates the upstream filter.
3. Probe first audio/video packet PTS/DTS after each seek and correlate with playback freeze, not merely encoder success. Use ephemeral synthetic files for code regression; avoid copying production media.
4. Inspect native request `subtitleMethod`, `subtitleStreamIndex`, `copyTimestamps`, `startTimeTicks` and actual `OutputVideoCodec`; current ATC diagnostics do not expose those scalars.
5. Consider narrowly scoped correction only after determining subtitle semantics. Setting `copyTimestamps=true`, changing subtitle delivery, or removing `asetpts` blindly can break unrelated playback/subtitle synchronization. **No video re-encode, permission expansion or credentials bypass.**

## Related independent issues (not direct proof)

- [Jellyfin #15845 – `noaccurate_seek` and subtitle sync](https://github.com/jellyfin/jellyfin/issues/15845)
- [Jellyfin #16165 – Android TV seeking problems](https://github.com/jellyfin/jellyfin/issues/16165)
- [Jellyfin #17712 – frozen picture while audio continues](https://github.com/jellyfin/jellyfin/issues/17712)

This investigation has not changed the public release, release manifest, production installation or main branch.
