# Architecture

One source tree targets net9/Jellyfin 10.11.11 and net10/Jellyfin 12.4.0, with isolated lock/intermediate/output paths. Runtime guards verify the pinned native server/API contract rather than accepting arbitrary versions.

1. `PlaybackInfoActionFilter` validates authenticated user/device/credential context, local source and selected track, current ordered rule, permissions and native client offers. It deep-copies the request-local profile before `AudioProfileTransformer` changes admissible audio offers. The native action executes exactly once.
2. `PlaybackPolicySessions` retains a bounded validated negotiation context. The progressive MKV filter requires the same verified credential/user/session/item/source relationship and revalidates the mutable audio track, current configuration and permissions. Device names and query IDs alone are not authorization.
3. `CodecRegistry` is the source of truth for supported encoder/layout/bitrate/transport combinations and dashboard choices. Unsafe or ambiguous cases retain native behavior; no later-rule fallback grants a broader policy.
4. `ProgressiveTimestampCompatibility` optionally sets native CopyTimestamps on the admitted video-copy/audio-transcode path. It does not patch FFmpeg commands, video processing, jobs/cache keys or progress reports.
5. Native playback/timeline and bounded UI diagnostics use sanitized structured fields. Global Debug is opt-in. The embedded administrator dashboard exposes rules, diagnostics and the independent compatibility option through native APIs.

Schema 3 preserves stable rule IDs/order, explicit scopes, disabled drafts and migration state. Unknown future schemas cannot be overwritten by older updates. Native user permissions remain authoritative. See [user behavior](user-guide.md), [codec limits](codec-capabilities.md) and [development](development.md).
