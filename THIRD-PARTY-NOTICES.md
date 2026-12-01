# Third-party notices

Project code is licensed **GPL-3.0-only**; the complete license is in [LICENSE](LICENSE). Published plugin ZIPs contain the own assembly/embedded dashboard, license/notices, package/native metadata and the own icon. Jellyfin, FFmpeg, .NET SDK, framework and test binaries are not bundled.

## Jellyfin plugin template

The initial `BasePlugin<TConfiguration>`/host-injected paths/XML-configuration pattern and standard GPL license were adapted from the [Jellyfin plugin template](https://github.com/jellyfin/jellyfin-plugin-template/tree/c93225a0a5a76d3843db05b4b5b77fcfc482fba3), Jellyfin contributors, GPL Version 3. Template attribution is retained; example pages/options were replaced by this project's implementation. Template package versions are not the current project's dependency versions.

## Host and development dependencies

`Jellyfin.Controller` and `Jellyfin.Model` are pinned to 10.11.11 or 12.4.0 by target and excluded from runtime copy. Their NuGet metadata declares GPL-3.0-only. The inspected [10.11.11 server source-root license](https://github.com/jellyfin/jellyfin/blob/1fbd8739292cce610231be93daf43368733edf63/LICENSE) is GPL Version 2; source-root and package declarations are not treated as interchangeable grants for every file. Jellyfin supplies its assemblies and .NET/ASP.NET Core at runtime.

The native Jellyfin.Api reference comes from the official portable host, not copied DTO/API source. Server/Android TV/FFmpeg source was inspected for interoperability; no implementation from those projects or DirectPlayForce was incorporated. No missing third-party license was treated as permission to copy code.

Framework/test dependencies, including Microsoft test tooling and xUnit, are development-only and not distributed in the plugin ZIP. Current versions, integrity hashes and transitive dependencies remain in project files and target-specific NuGet lockfiles. Review the specific package/file notices and redistribution obligations when dependencies or package contents change.
