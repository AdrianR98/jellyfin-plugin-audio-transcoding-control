# Changelog

## Maintenance

- Consolidate current documentation, remove obsolete reports/screenshots and retired development helpers, and retain timestamp reproduction tools where relevant. No runtime, package, manifest or version change.

## 0.4.0 — 2026-12-01

- Share source and the 102 existing tests between net9/Jellyfin 10.11.11 and net10/Jellyfin 12.4.0; add a pinned-host identity check. Retain schema 3 and existing security/policy behavior.
- Adapt the test host constructor and use regular token-header authentication in the dashboard. Add isolated SDK/server preparation and per-platform lock/output files.
- Package a native ATC tile image based on the existing SVG; no web-style injection.
- Retain Timestamp Preservation: native 12.4/FFmpeg 8.1.3 reproduces the audio/video timestamp-domain mismatch; native CopyTimestamps preserves the source timeline in server tests. Scoped user-confirmed 12.4 hardware acceptance completed on 2026-12-01; Timestamp Preservation remains experimental.
- Prepare paired 0.4.0.0/net9 and 0.4.0.1/net10 versions under the same GUID. Native catalog checks exclude the 12 build on 10.11.11. Published together in regular v0.4.0 with native platform-specific catalog selection.

- Review corrections report the installed assembly version, give platform-specific API preparation guidance and verify actual package assembly metadata. Final corrected builds passed 104 tests per target. Approved ZIPs were published without rebuilding.
- User-confirmed Dolby Vision, AC3 5.1, smooth playback, seeking/timeline/resume, track changes and subtitle synchronization in the scoped setup; no universal compatibility claim. See docs/compatibility.md.

## 0.3.0 — M3 regular release

- Central native codec registry, manual targets and explicit input codec/channel filters; no automatic target or fallback list.
- Prefer compatible target audio unchanged; migrate mono/stereo exceptions as first-match blockers. Schema 3 preserves IDs, scopes, ordering, activation and the timestamp setting.
- Revalidate original client offers on mutable tracks; reject unsupported native same-codec re-encodes and encoder/layout/bitrate combinations. Preserve credential/session isolation and native video handling.
- Registry-driven dashboard options, unified dropdowns, upper dirty-state Save, global Debug switch, compact sanitized report and separate Compatibility view. Keep cards, device management and EN/DE.
- 85 automated tests, 287 admitted synthetic bitrate/channel cases, native MKV/HLS checks, targeted seeks/resume and bitstream evidence. Scoped hardware acceptance was reported on 2026-12-01; see the published v0.3.0 release notes. The final corrected build passed 102 tests.

## 0.2.6 — native timestamp preservation option

- Promote the validated local candidate to the existing sequential version/catalog system. Same plugin GUID and schema; no separate Stable, Preview or RC channels and no build suffix.
- Timestamp Preservation remains an experimental, independently configurable, default-off feature. Fire TV compatibility remains unconfirmed pending manual validation.
- Playback implementation is unchanged from the local candidate; existing 56 tests rerun for publication.

### Candidate evidence retained from 0.2.6-experimental.1

- Add a default-off native CopyTimestamps compatibility checkbox, separate from audio-policy configuration, for validated finite progressive MKV video copy with audio re-encoding.
- Retain all native identity/permission checks and audio limits. No FFmpeg command patching, report offsets or alternate job/cache handling.
- Six off/on native comparisons preserve original timestamp domains, video packet hashes and AC3 5.1/640000; native text-burn asetpts suppression and cache reuse requirements documented.
- Release build and 56 tests passed. Fire TV timeline, resume, receiver and Dolby Vision results remain pending.

## 0.2.5 — M2.5, expandable cards and rule management pre-release

- Mount a single inline editor inside the expanded full-width rule card; start collapsed, retain unsaved edits and preserve native dashboard integration.
- Fix overflow menus covered by subsequent disabled cards due to opacity stacking contexts. Resolve actions by stable rule IDs and use native named deletion confirmation.
- Remove validation from routine editor synchronization and management. Validate activation and Save; retain disabled drafts and empty rule lists without implicit All scopes.
- Add structured rule action results, positions, internal IDs, counts and dirty state to sanitized UI/native server diagnostics.
- Release build and 51 tests passed; focused native Jellyfin Web checks cover one/two/seven cards, all deletions including empty new drafts, save/reload, cancellation, retained edits and responsive layouts.
- Compare available production Dark Knight/Dune/LOTR logs: actual AC3 5.1(side), 48 kHz, 640 kbit/s with video copy and written frames. Receiver/client output remains unproven for Dark Knight; no playback changes.

## 0.2.4 — M2.4, playback association and dashboard pre-release

- Correct header-device versus token-registration context lookup using a verified native credential/user association and process-local HMAC; reject unrelated or ambiguous contexts without trusting routing IDs or names.
- Revalidate mutable audio tracks and current rules/permissions. Preserve compatible multi-track AC3 direct playback and stereo while retaining playback context. Keep video processing and native jobs unchanged.
- Redesign the native dashboard with scoped responsive cards, summaries, switches, overflow actions, collapsible editing, separate diagnostics, and English/German support.
- Group native device registrations for display only; retain independently selected IDs, missing entries, activity filtering and search. Require explicit confirmation for assignment replacement/keeping both; never delete registrations or revoke credentials.
- Native FFmpeg verification: AC3 six-channel/640000 with HEVC copy across automatic renegotiation, track changes, seeking/resume; unrelated credential retains AAC. 50 tests and focused native UI smoke; dark/light screenshots. Real Fire TV and receiver confirmation remains pending.

## 0.2.3 — M2.3, progressive identity compatibility pre-release

- Separate the authenticated device from the native progressive job-routing DeviceId. Keep exact authenticated user/device/session lookup; additionally accept only the exact decoded device transport value captured from that context's successful native PlaybackInfo response.
- Retain current rule/item/source/track/permission checks and all video arguments. Reject unissued differences, duplicate query identities and query/bound-argument disagreement; do not normalize opaque identities or authenticate using query values.
- Add per-field identity origins/presence, process-pseudonymized references, individual comparison results, context lookup results, specific skip reasons and a shared negotiation reference at Debug.
- Use a versioned native dashboard page name with the existing stable alias. Display UI 0.2.3.0 and report actual client UI version separately from the server build; cached older clients are labeled unknown when they omit their version. Checkbox selection and validation behavior are unchanged.
- Release build, 48 existing/focused test cases and one targeted native header-to-token-only progressive check: synthetic TrueHD to AC3 six-channel/640000 with HEVC copy. Both native page addresses serve the new resource.
- The exact productive mismatch is not established by the old aggregate log. Native URL decoding differences are reproduced; no speculative device aliases or relaxed authenticated-device matching are introduced. Real Fire TV/receiver confirmation remains required.

## 0.2.2 — M2.2, real-device path compatibility pre-release

- Fix the video-source flag/audio-permission mismatch; resolve omitted source IDs only for a unique native source and distinguish source/track/profile reasons at Debug.
- Support offered HTTP MKV AC3 profiles and a bounded negotiated progressive-MKV audio hook for the native video-transcoding-denied fallback. Recheck rule/session/source/track/permissions; no global AAC replacement or video argument changes.
- Preserve compatible AC3 copy only within native remux/copy permission; support seven-channel source metadata for AC3 downmix and retain stereo preservation.
- Replace multiselects with searchable checkbox lists, counts/highlighting, client/version/activity details and retained unavailable selections.
- Add inline field errors, specific reasons, internal rule position/ID and selection counts. Capture actual HTTP status or explicit unknown, and saved/active rule totals.
- Native isolated MKV proof: HEVC copy, AC3 six-channel/640000 output, generated progressive URL, unmatched/unnegotiated AAC controls and permitted AC3 copy. Synthetic TrueHD input was six-channel; eight-channel TrueHD and seven-channel DTS use focused fixtures.
- Preserve schema 2/GUID/earlier releases. No production changes, new dependencies or CI.

## 0.2.1 — M2.1, dashboard hotfix pre-release

- Fix actual Jellyfin Web 10.11.11 incompatibility: the global legacy ApiClient has no getDevices method; use its authenticated ajax/getUrl transport for GET /Devices.
- Recoverable, step-specific initialization with independent handlers, stale-request guards, visible disabled states and Reload after failure. Preserve schema 2 configurations and rules.
- Add the native Audio Transcoding Control dashboard entry under Plugins using PluginPageInfo.
- Add early [ATC:UI] console/report diagnostics and a bounded native administrator-only logging bridge, with controlled codes and sanitized method frames rather than raw messages, HTTP payloads or identifiers.
- Verify native Web 10.11.11 initialization, rule controls, selections, save/reload, sidebar navigation, reopen, copy report and injected request failures on a disposable local server. Existing tests retained; one focused endpoint validation check added.
- No production server changes, dependency additions or CI/browser framework.

## 0.2.0 — M2, experimental pre-release

- Ordered independent AC3 rules with device/user multiselection, explicit All options, first-match priority and safe identity validation.
- Schema 2 and one-time migration preserving legacy switches and exact selections; new installations remain disabled.
- Native English/German dashboard: rule editing, duplication, reordering, missing selections, overlap warnings and save validation.
- Configurable AC3 channel/bitrate limits and original AC3/mono/stereo preservation, retaining native permission and video constraints.
- Hot-reloaded structured native diagnostics, request correlation, stable event IDs, category controls, safe profile snapshots and read-only native offer analysis.
- Debug/Trace diagnostics remain visible through labeled Information entries when the global logger accepts only Information.
- Reproducible versioned package and public catalog entry, retaining 0.1.0.0 as a fallback.
- Release build and existing tests plus five focused checks passed. Native update/dashboard and hardware playback validation remain user-owned; no production changes were performed.

## 0.1.0 — M1 / M1.1, experimental pre-release

- Native PlaybackInfo integration and opt-in exact device/user AC3 policy.
- Deep profile copying, native user/video constraints and safe bypass paths.
- Isolated native server/FFmpeg evidence: HEVC video copy with AC3 six-channel / 640000 bit/s output; direct AAC streaming bypass also demonstrated.
- Private controlled installation/rollback preparation and practical test matrix.
- Published package and catalog entry retained unchanged by M2. Real Fire TV/receiver/HDR/Dolby Vision behavior was not established.

## M0 — project foundation

- GPL plugin template, pinned Jellyfin 10.11.11 / .NET 9 references, source analysis and isolated MVC/StreamBuilder discovery tests.
