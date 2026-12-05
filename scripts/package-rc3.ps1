param([Parameter(Mandatory)][string]$RuntimeStage,[Parameter(Mandatory)][string]$Client,[Parameter(Mandatory)][string]$Service,[Parameter(Mandatory)][string]$Native,[Parameter(Mandatory)][string]$Compiler,[Parameter(Mandatory)][string]$OutDir,[Parameter(Mandatory)][string]$TapBundle)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
if(Test-Path -LiteralPath $OutDir){throw 'Preserving previous candidate; choose a new output directory'}
[void][IO.Directory]::CreateDirectory($OutDir);$stage=Join-Path $OutDir 'stage'
Copy-Item -LiteralPath $RuntimeStage -Destination $stage -Recurse
$seen=@{}
foreach($root in @($Service,$Client)){foreach($file in Get-ChildItem $root -Recurse -File){$relative=$file.FullName.Substring($root.Length+1);$hash=(Get-FileHash -LiteralPath $file.FullName).Hash;if($seen.ContainsKey($relative) -and $seen[$relative] -ne $hash){throw "Shared runtime mismatch: $relative"};$seen[$relative]=$hash}}
foreach($root in @($Service,$Client)){Copy-Item -LiteralPath (Get-ChildItem -LiteralPath $root | Select-Object -ExpandProperty FullName) -Destination $stage -Recurse -Force}
foreach($name in @('AuroraSpectral.dll','Spectral.ps.cso','Spectral.vs.cso','AuroraDrop.VisualLab.exe')){Copy-Item -LiteralPath (Join-Path $Native $name) -Destination $stage -Force}
foreach($name in @('install.ps1','uninstall.ps1','restore.ps1','restore.cmd','setup-tap.ps1','native-tools.ps1','preflight.ps1','native-signing.ps1','migration-journal.ps1')){Copy-Item -LiteralPath "$repo/installer/$name" -Destination $stage -Force}
& "$PSScriptRoot/stage-offline-tap.ps1" -Bundle $TapBundle -Stage $stage | Out-Host
python "$PSScriptRoot/patch-discovery.py" "$stage/airdrop"
if($LASTEXITCODE){throw 'Discovery patch failed'}
. "$PSScriptRoot/toolchain.ps1";$tools=Initialize-Toolchain
$sparse=Join-Path $OutDir 'sparse';[void][IO.Directory]::CreateDirectory("$sparse/Assets")
$manifest=(Get-Content "$repo/installer/sparse/AppxManifest.xml" -Raw).Replace('<DisplayName>nekodrop</DisplayName>','<DisplayName>AuroraDrop</DisplayName>').Replace('<PublisherDisplayName>nekodrop project</PublisherDisplayName>','<PublisherDisplayName>AuroraDrop — Based on nekodrop</PublisherDisplayName>').Replace('DisplayName="nekodrop"','DisplayName="AuroraDrop"')
[IO.File]::WriteAllText("$sparse/AppxManifest.xml",$manifest,[Text.UTF8Encoding]::new($false))
Copy-Item "$repo/app/assets/auroradrop.png" "$sparse/Assets/logo.png"
$msix=Join-Path $OutDir 'nekodrop-shell.msix'
& (Join-Path (Split-Path $tools.SignTool) 'makeappx.exe') pack /nv /d $sparse /p $msix
if($LASTEXITCODE){throw 'Sparse package failed'}
Copy-Item -LiteralPath $msix -Destination "$stage/shell/nekodrop-shell.msix" -Force
Copy-Item -LiteralPath "$repo/docs/harmony-rc3" -Destination "$stage/rc3-reports" -Recurse
[IO.File]::WriteAllText("$stage/README-INSTALL.txt","AuroraDrop v1.0.2-rc.3 - LOCAL CANDIDATE, NO-GO. Full runtime, not portable. Default sounds come from the supplied client build; retain their Sounds notices and obtain public clearance before publication. TAP is embedded for offline installation; double-click Setup. Shared service migration or TAP repair requires consent. Read rc3-reports and offline TAP audit. Never publish before all P0 acceptance is complete.")
$commit=(& git -C $repo rev-parse HEAD).Trim()
@{sourceCommit=$commit;candidate='1.0.2-rc.3';gate='NO-GO';baseRuntime=$RuntimeStage;driverRedistributionChanged=$true;tapBundleSHA256=(Get-FileHash -LiteralPath (Join-Path $TapBundle 'bundle.json')).Hash;runtimeDownloads=$false} | ConvertTo-Json | Set-Content "$stage/BUILD-PROVENANCE.json" -Encoding utf8
foreach($name in @('Start-AuroraDrop-Setup.ps1','Setup-Prerequisites.ps1')){Copy-Item "$repo/scripts/$name" $OutDir}
[void][IO.Directory]::CreateDirectory("$OutDir/Bootstrap")
Copy-Item "$repo/installer/native-tools.ps1","$repo/installer/migration-journal.ps1" "$OutDir/Bootstrap"
Copy-Item "$repo/installer/offline-tap.ps1" "$OutDir/Bootstrap"
$cmd='@echo off'+"`r`n"+'set "AURORA_PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"'+"`r`n"+'if defined PROCESSOR_ARCHITEW6432 set "AURORA_PS=%SystemRoot%\Sysnative\WindowsPowerShell\v1.0\powershell.exe"'+"`r`n"+'"%AURORA_PS%" -NoProfile -ExecutionPolicy Bypass -File "%~dp0Start-AuroraDrop-Setup.ps1" -Setup "%~dp0AuroraDrop-v1.0.2-rc.3-Setup-x64.exe" -Install'+"`r`n"
[IO.File]::WriteAllText("$OutDir/Start-AuroraDrop-Setup.cmd",$cmd,[Text.Encoding]::ASCII)
$version='1.0.2-rc.3';$iss=& "$PSScriptRoot/write-production-installer.ps1" -Stage $stage -OutDir $OutDir -Version $version
& $Compiler /Q $iss
if($LASTEXITCODE){throw 'Installer compile failed'}
Compress-Archive -LiteralPath (Get-ChildItem $stage | Select-Object -ExpandProperty FullName) -DestinationPath "$OutDir/AuroraDrop-v$version-x64.zip"
Get-ChildItem $stage -Recurse -File | ForEach-Object {@{path=$_.FullName.Substring($stage.Length+1);sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}} | ConvertTo-Json | Set-Content "$OutDir/payload-manifest.json" -Encoding utf8
Get-FileHash "$OutDir/AuroraDrop-v$version-Setup-x64.exe","$OutDir/AuroraDrop-v$version-x64.zip" | Format-List | Out-File "$OutDir/SHA256SUMS.txt"
