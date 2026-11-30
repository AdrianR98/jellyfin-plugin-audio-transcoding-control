[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$local = Join-Path $root '.local'
New-Item -ItemType Directory -Force -Path $local | Out-Null
$jobs = @(
    @{Name='jellyfin12.4.zip'; Destination='server12'; Url='https://repo.jellyfin.org/files/server/windows/stable/v12.4/amd64/jellyfin_12.4-amd64.zip'; Algorithm='SHA256'; Hash='d62b5b30390213680fd1fae5484082ae27b2a778cfd40a473ad7b1e4147d75a6'},
    @{Name='dotnet-sdk-10.zip'; Destination='dotnet10'; Url='https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.404/dotnet-sdk-10.0.404-win-x64.zip'; Algorithm='SHA512'; Hash='330ddd2665b43cd2e428216a0d8ea1ac7bb19b5434fdc530e62010dc3b52823a620bf95489d628e1ed6f5122401793ee4887cca4a019122361a1231497f632ee'}
)
foreach ($job in $jobs) {
    $archive = Join-Path $local $job.Name
    if (-not (Test-Path -LiteralPath $archive)) { Invoke-WebRequest -Uri $job.Url -OutFile $archive }
    if ((Get-FileHash -LiteralPath $archive -Algorithm $job.Algorithm).Hash.ToLowerInvariant() -ne $job.Hash) { throw 'Downloaded archive hash mismatch.' }
    $destination = Join-Path $local $job.Destination
    if (-not (Test-Path -LiteralPath $destination)) { Expand-Archive -LiteralPath $archive -DestinationPath $destination }
}
if ((Get-FileHash -LiteralPath (Join-Path $local 'server12/jellyfin/Jellyfin.Api.dll') -Algorithm SHA256).Hash.ToLowerInvariant() -ne '6a960ae661b4cd9a902395889892217fecb18a9eca1ed724a7deeb2067964fe5') { throw 'Unexpected Jellyfin 12 API binary.' }
'Prepared portable Jellyfin 12.4 and local SDK 10.0.404; no server or service started.'
