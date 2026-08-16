$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\SimpleOfflineGarageCRM.UI\SimpleOfflineGarageCRM.UI.csproj'
$output = Join-Path $root 'artifacts\offline-win-x64'
$zip = Join-Path $root 'artifacts\SimpleOfflineGarageCRM-v1.3.0-Offline-win-x64.zip'

if (Test-Path $output) { Remove-Item $output -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish $project -p:PublishProfile=Offline-win-x64 --configuration Release
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
Get-ChildItem $output -Filter '*.pdb' -Recurse -File | Remove-Item -Force
Compress-Archive -Path (Join-Path $output '*') -DestinationPath $zip -CompressionLevel Optimal

Write-Host ''
Write-Host "Offline application created at: $output" -ForegroundColor Green
Write-Host "Portable release ZIP created at: $zip" -ForegroundColor Green
Write-Host 'Copy the complete folder to a Windows 10/11 x64 PC and run SimpleOfflineGarageCRM.exe.'
Write-Host 'No internet connection or separate .NET installation is required.'
