$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw 'Install .NET 10 SDK first.' }
dotnet restore CounterpartyRisk.slnx
if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
dotnet build CounterpartyRisk.slnx --no-restore
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet test CounterpartyRisk.slnx --no-build
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
$secret = Read-Host 'Initial admin password (10+ characters; ignored if account exists)' -AsSecureString
$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secret)
try { $env:RISK_ADMIN_PASSWORD = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
try { dotnet run --project src/Findirector.Web --urls http://localhost:5080 }
finally { Remove-Item Env:RISK_ADMIN_PASSWORD -ErrorAction SilentlyContinue }
