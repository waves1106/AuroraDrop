# SPDX-License-Identifier: GPL-2.0-only
param([Parameter(Mandatory)][string]$Bundle,[Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference='Stop'
if(-not(Test-Path -LiteralPath (Join-Path $Bundle 'bundle.json'))){throw 'A complete, pinned offline TAP bundle is required at build time'}
if(Test-Path -LiteralPath (Join-Path $Stage 'tap')){throw 'Preserve existing TAP payload; use a fresh stage'}
Copy-Item -LiteralPath $Bundle -Destination (Join-Path $Stage 'tap') -Recurse
foreach($name in @('offline-tap.ps1','bootstrap-offline.ps1')){Copy-Item -LiteralPath (Join-Path "$PSScriptRoot/../installer" $name) -Destination $Stage}
. (Join-Path "$PSScriptRoot/../installer" 'offline-tap.ps1')
Assert-OfflineTapBundle $Stage
