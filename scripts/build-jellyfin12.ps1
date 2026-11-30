[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $PSScriptRoot 'prepare-jellyfin12.ps1')
$context = Join-Path $root '.local/sdk-context12'
New-Item -ItemType Directory -Force -Path $context | Out-Null
'{"sdk":{"version":"10.0.404","rollForward":"disable"}}' | Set-Content -LiteralPath (Join-Path $context 'global.json') -Encoding utf8
$dotnet = Join-Path $root '.local/dotnet10/dotnet.exe'
$solution = Join-Path $root 'Jellyfin.Plugin.AudioTranscodingControl.sln'
Push-Location -LiteralPath $context
try {
    & $dotnet restore $solution -p:JellyfinPlatform=12 --locked-mode
    if ($LASTEXITCODE -ne 0) { throw 'Jellyfin 12 locked restore failed.' }
    & $dotnet build $solution -c Release -p:JellyfinPlatform=12 --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Jellyfin 12 build failed.' }
    if ($Test) {
        & $dotnet test $solution -c Release -p:JellyfinPlatform=12 --no-build --no-restore --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Jellyfin 12 tests failed.' }
    }
} finally { Pop-Location }
