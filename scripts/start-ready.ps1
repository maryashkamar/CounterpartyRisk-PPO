$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
Set-Location (Join-Path $PSScriptRoot '../ready')
$secret = Read-Host 'Initial admin password (10+ characters; ignored if account exists)' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try { $env:RISK_ADMIN_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
try { dotnet Findirector.Web.dll --urls http://localhost:5080 }
finally { Remove-Item Env:RISK_ADMIN_PASSWORD -ErrorAction SilentlyContinue }
