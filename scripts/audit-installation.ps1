# Public-metadata-only local inspection; never mutates an installation.
param([string]$Target="$env:ProgramFiles\AuroraDrop",[Parameter(Mandatory)][string]$ReportPath)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $ReportPath){throw 'Use a new report path'}
$service=Get-CimInstance Win32_Service -Filter "Name='NekoDropService'" | Select-Object Name,State,StartMode,PathName,ProcessId
$files=@(if(Test-Path -LiteralPath $Target){Get-ChildItem -LiteralPath $Target -File | Select-Object Name,Length})
@{target=$Target;service=$service;files=$files;scope='Read-only public metadata; no credentials or private keys'} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $ReportPath -Encoding UTF8
