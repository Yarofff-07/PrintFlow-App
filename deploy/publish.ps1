# Builds PrintFlow for the workshop computer into artifacts\PrintFlow.
# The build is self-contained: the workshop computer does not need .NET installed.
# Usage (from the repository root): powershell -ExecutionPolicy Bypass -File deploy\publish.ps1

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'artifacts\PrintFlow'

if (Test-Path $output) { Remove-Item $output -Recurse -Force }
dotnet publish (Join-Path $root 'src\PrintFlow\PrintFlow.csproj') -c Release -r win-x64 --self-contained true -o $output
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

Copy-Item (Join-Path $PSScriptRoot 'install.ps1'), (Join-Path $PSScriptRoot 'uninstall.ps1') $output
Write-Host "Done: $output"
Write-Host 'Copy this folder to the workshop computer and run install.ps1 there as administrator.'
