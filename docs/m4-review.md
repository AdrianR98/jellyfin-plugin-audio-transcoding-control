# M4 cumulative review corrections

Published as [v0.4.0](releases/v0.4.0.md). The approved ZIPs are unchanged; this document preserves earlier investigation/review evidence.
2026-12-01. Historical pre-publication review evidence for the unchanged released binaries. Source correction commit: `a0b190a2c6105f1c95a2c243a32a4706ce1dbcde`. Existing target versions, GUID and root catalog remain unchanged. The final documentation commit is separate; these packages belong to this reviewed source candidate.

| Finding | Outcome | Correction and focused evidence |
|---|---|---|
| ATC-01 | Confirmed / corrected | `Controllers/UiDiagnosticsController.cs`: structured `ServerPluginVersion` comes from the installed plugin assembly, separate from client UI 0.4.0. No other misleading current hardcoded server-version fields found; historical versions unchanged. New `CriticalUiDiagnosticReportsActualInstalledAssemblyVersion` regression runs on both targets. Native administrator POST/log confirmed 0.4.0.0 and 0.4.0.1. |
| ATC-02 | Confirmed / corrected | Plugin `.csproj`: missing API guidance uses the target's `JellyfinVersion` and preparation script. Direct negative MSBuild checks confirmed 10.11.11/prepare-test-server and 12.4.0/prepare-jellyfin12. |
| Packaging supplement | Confirmed framework/name gap / corrected | `scripts/package.ps1` retains version/foreign-DLL checks and additionally checks actual PE assembly name, version and TargetFrameworkAttribute via `scripts/AssemblyMetadata`. Framework is recorded in package metadata. Wrong-platform DLL rejected before ZIP creation. Candidate assemblies are inspected as metadata, never executed; no new plugin dependency. |

## Final verification

- **104/104 automated tests passed per target**, Release builds: **0 warnings / 0 errors**. Existing SDKs, laboratories and fixtures reused. No broad matrices repeated.
- Both final packages loaded Active on isolated 10.11.11 / 12.4.0; configuration bytes preserved, package contents, actual assembly/framework and DLL/ZIP hashes checked. Own processes validated by executable path/arguments and server ID before native shutdown; all stopped.
- Native corrected version diagnostics and one existing AC3 progressive MKV smoke per target passed: AC3, six channels, 640000 bit/s, HEVC copy; native CopyTimestamps retained. Policy, registry, schema 3, credential/session binding, permissions, strict version guards and video handling unchanged.

## Final local packages

Directory: `work/m4-review-packages/`. Existing older packages were not overwritten. Six entries only: plugin DLL, license/notices, native icon and two metadata files; no host/development DLLs.

| Assembly / framework | ZIP | SHA256 | MD5 |
|---|---|---|---|
| 0.4.0.0 / net9.0 | `Jellyfin.Plugin.AudioTranscodingControl-0.4.0-jellyfin-10.11.11.zip` | `a98b79ab56aa48859b49e233d8ba0fcd6265879bdc93f3450aa5a103ca931b53` | `6c45df56316768b3e18a3113d12d92df` |
| 0.4.0.1 / net10.0 | `Jellyfin.Plugin.AudioTranscodingControl-0.4.0-jellyfin-12.4.0.zip` | `2054c35a9461cf4b871cb2bd43be6118edde5344764d0c187d82b96b4c962c28` | `0cc51759fb4cb14392149eb8f7bd4d3b` |

[Sanitized verification and DLL hashes](evidence/m4-review-verification.json). [Inactive manifest proposal](evidence/m4-manifest-proposal.json) now uses the new MD5 values; older entries retained. At that historical review stage future asset URLs were not asserted publicly reachable; current public verification is recorded in the release notes.

At the review stage there was no release, tag, main merge or public catalog activation. No productive service/data/configuration changes. No fundamental blocker remains. Hardware acceptance was subsequently confirmed by the user in the scoped setup; see the publication notes above.
