# Development and packaging

Run commands from the repository root in PowerShell. Use isolated data/configuration/ports; never point test helpers at a productive server. These are development instructions, not installation steps.

## Jellyfin 10.11.11 / net9.0

The repository pins SDK 9.0.201 and locked dependencies.

```powershell
./scripts/prepare-test-server.ps1
./scripts/test.ps1
./scripts/package.ps1 -JellyfinPlatform 10 -OutputDirectory ./work/package10
```

`test.ps1` includes the Release build. Use `build.ps1` for build-only work, optionally `-VerifyDeterminism` when justified.

## Jellyfin 12.4.0 / net10.0

Preparation downloads/verifies a local SDK 10.0.404 and portable server; neither is installed as a service. The build script uses its pinned SDK context.

```powershell
./scripts/build-jellyfin12.ps1 -Test
./scripts/package.ps1 -JellyfinPlatform 12 -OutputDirectory ./work/package12
```

Both targets share source/tests and use separate lock/intermediate/output paths. Runtime guards pin the supported server/API revisions; do not remove or relax them to make a build pass. The released corrected source passed 104 tests per target; see [review evidence](m4-review.md).

## Package contents

Each published ZIP contains exactly six entries:

- `Jellyfin.Plugin.AudioTranscodingControl.dll`, including its embedded dashboard.
- `LICENSE` and `THIRD-PARTY-NOTICES.md`.
- `package-manifest.json`.
- `meta.json` and `atc.png` for native plugin metadata/image delivery.

Host DLLs, SDK/FFmpeg binaries, tests, PDBs, private configuration and logs are excluded. The packager verifies the actual assembly name/version/framework and rejects foreign DLLs or an existing output ZIP. MD5 is the native catalog checksum; SHA256 and MD5 sidecars accompany the public assets. Never rebuild or replace approved published artifacts as a documentation update. ZIP reproducibility was checked in the same build environment during development.

## Evidence and architecture

[Current release](releases/v0.4.0.md), [playback pipeline](playback-pipeline.md), [codec capabilities](codec-capabilities.md), [M4 port](m4.0.md) and [review corrections](m4-review.md) describe successive verified layers. [Original architecture](architecture.md), [initial build status](build-status.md) and milestone reports are historical. No CI or additional browser-test framework is required. No build/test campaign was repeated for this documentation cleanup.
