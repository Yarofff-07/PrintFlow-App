# Removes the PrintFlow service, its program folder and firewall rule. Run as administrator.
# The data folder (database, STL files, backups) and the certificate are kept unless asked.

param(
    [string]$InstallDir = "$env:ProgramFiles\PrintFlow",
    [switch]$RemoveCertificate
)

$ErrorActionPreference = 'Stop'
$serviceName = 'PrintFlow'

$service = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
if ($service) {
    if ($service.Status -ne 'Stopped') {
        Stop-Service -Name $serviceName
        $service.WaitForStatus('Stopped', '00:00:30')
    }
    sc.exe delete $serviceName | Out-Null
}

Get-NetFirewallRule -DisplayName 'PrintFlow' -ErrorAction SilentlyContinue | Remove-NetFirewallRule
if (Test-Path $InstallDir) { Remove-Item $InstallDir -Recurse -Force }

if ($RemoveCertificate) {
    Get-ChildItem Cert:\LocalMachine\My, Cert:\LocalMachine\Root |
        Where-Object { $_.Subject -eq 'CN=PrintFlow' } |
        Remove-Item
}

Write-Host "PrintFlow is removed. The data folder was kept: $env:ProgramData\PrintFlow"
