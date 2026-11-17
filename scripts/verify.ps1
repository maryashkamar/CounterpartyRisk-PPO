$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
New-Item -ItemType Directory -Force validation | Out-Null
dotnet restore CounterpartyRisk.slnx 2>&1 | Tee-Object validation/restore.txt
if ($LASTEXITCODE -ne 0) { throw 'Restore failed' }
dotnet build CounterpartyRisk.slnx --no-restore 2>&1 | Tee-Object validation/build.txt
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
dotnet test CounterpartyRisk.slnx --no-build --logger 'trx;LogFileName=results.trx' --results-directory validation
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
dotnet publish src/Findirector.Web -c Release -o publish 2>&1 | Tee-Object validation/publish.txt
if ($LASTEXITCODE -ne 0) { throw 'Publish failed' }
