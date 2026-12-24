# Installs or updates PrintFlow as a Windows service with HTTPS. Run as administrator from the
# published folder: powershell -ExecutionPolicy Bypass -File .\install.ps1
# Data (database, STL files, backups, logs) is kept in $DataDir and is never deleted by this script.

param(
    [string]$InstallDir = "$env:ProgramFiles\PrintFlow",
    [string]$DataDir = "$env:ProgramData\PrintFlow",
    [int]$HttpsPort = 5443,
    [int]$HttpPort = 5080
)

$ErrorActionPreference = 'Stop'
$serviceName = 'PrintFlow'

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Run this script as administrator.'
}

# 1. Stop the old version when updating.
$service = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
if ($service -and $service.Status -ne 'Stopped') {
    Write-Host 'Stopping the running service...'
    Stop-Service -Name $serviceName
    $service.WaitForStatus('Stopped', '00:00:30')
}

# 2. Copy the program.
Write-Host "Copying the program to $InstallDir..."
New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Get-ChildItem -Path $PSScriptRoot -Exclude 'appsettings.Production.json' |
    Copy-Item -Destination $InstallDir -Recurse -Force

# 3. Data folder, readable only by administrators and the service (it holds customer data).
New-Item -ItemType Directory -Force -Path $DataDir | Out-Null
icacls $DataDir /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-Null

# 4. A self-signed certificate for this computer's name and addresses, valid for 5 years.
$certificate = Get-ChildItem Cert:\LocalMachine\My |
    Where-Object { $_.FriendlyName -eq 'PrintFlow' -and $_.NotAfter -gt (Get-Date).AddDays(30) } |
    Select-Object -First 1
if (-not $certificate) {
    Write-Host 'Creating the HTTPS certificate...'
    $names = @("DNS=$env:COMPUTERNAME", 'DNS=localhost')
    $names += Get-NetIPAddress -AddressFamily IPv4 |
        Where-Object { $_.IPAddress -ne '127.0.0.1' -and $_.PrefixOrigin -ne 'WellKnown' } |
        ForEach-Object { "IPAddress=$($_.IPAddress)" }
    $names += 'IPAddress=127.0.0.1'
    $certificate = New-SelfSignedCertificate -Subject 'CN=PrintFlow' -FriendlyName 'PrintFlow' `
        -TextExtension @("2.5.29.17={text}$($names -join '&')") `
        -CertStoreLocation Cert:\LocalMachine\My -NotAfter (Get-Date).AddYears(5) `
        -KeyExportPolicy NonExportable -KeyAlgorithm RSA -KeyLength 2048
}

# The public part, for trusting the certificate on the other computers of the workshop.
$publicCertificate = Join-Path $DataDir 'PrintFlow.cer'
Export-Certificate -Cert $certificate -FilePath $publicCertificate | Out-Null
if (-not (Get-ChildItem Cert:\LocalMachine\Root | Where-Object Thumbprint -eq $certificate.Thumbprint)) {
    Import-Certificate -FilePath $publicCertificate -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
}

# 5. Settings for this computer.
$settings = [ordered]@{
    Storage    = @{ DataDirectory = $DataDir }
    https_port = $HttpsPort
    Kestrel    = @{
        Endpoints = [ordered]@{
            Http  = @{ Url = "http://*:$HttpPort" }
            Https = @{
                Url         = "https://*:$HttpsPort"
                Certificate = @{ Subject = 'PrintFlow'; Store = 'My'; Location = 'LocalMachine'; AllowInvalid = $true }
            }
        }
    }
}
$settings | ConvertTo-Json -Depth 6 | Set-Content -Path (Join-Path $InstallDir 'appsettings.Production.json') -Encoding UTF8

# 6. The service: starts with Windows and restarts after a crash.
if (-not $service) {
    Write-Host 'Registering the service...'
    New-Service -Name $serviceName -DisplayName 'PrintFlow' -StartupType Automatic `
        -BinaryPathName "`"$InstallDir\PrintFlow.exe`"" `
        -Description 'PrintFlow: order management for the 3D printing workshop.' | Out-Null
    sc.exe failure $serviceName reset= 86400 actions= restart/60000/restart/60000/restart/60000 | Out-Null
}

# 7. Allow other computers of the private network to connect.
if (-not (Get-NetFirewallRule -DisplayName 'PrintFlow' -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName 'PrintFlow' -Direction Inbound -Protocol TCP `
        -LocalPort $HttpsPort, $HttpPort -Action Allow -Profile Domain, Private | Out-Null
}

Start-Service -Name $serviceName
Write-Host ''
Write-Host "PrintFlow is running: https://$($env:COMPUTERNAME):$HttpsPort"
Write-Host "On this computer, create the account at https://localhost:$HttpsPort/Account/Setup"
Write-Host "Certificate for the other computers: $publicCertificate"
