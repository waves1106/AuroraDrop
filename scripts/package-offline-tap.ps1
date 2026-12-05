# SPDX-License-Identifier: GPL-2.0-only
# Preserve accepted rc.3 binaries; optionally restore upstream worker sources.
param([Parameter(Mandatory)][string]$RuntimeStage,[Parameter(Mandatory)][string]$TapBundle,
 [Parameter(Mandatory)][string]$Compiler,[Parameter(Mandatory)][string]$OutDir,
 [string]$Version='1.0.2-rc.3.offline1',[string]$Engine='')
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Preserving existing artifacts; choose fresh output'}
$repo=Split-Path $PSScriptRoot -Parent
[void][IO.Directory]::CreateDirectory($OutDir)
$stage=Join-Path $OutDir 'stage';Copy-Item -LiteralPath $RuntimeStage -Destination $stage -Recurse
foreach($name in @('install.ps1','setup-tap.ps1','native-tools.ps1','preflight.ps1')){
 Copy-Item -LiteralPath "$repo/installer/$name" -Destination $stage -Force
}
if($Engine){
 Copy-Item -LiteralPath (Get-ChildItem -LiteralPath $Engine -File|Where-Object {$_.Extension -eq '.py' -or $_.Name -eq 'LICENSE'}|Select-Object -ExpandProperty FullName) -Destination "$stage/airdrop" -Force
 Copy-Item -LiteralPath "$repo/installer/nekodrop_identity.py" -Destination "$stage/airdrop" -Force
 Copy-Item -LiteralPath "$repo/installer/quickshare-bridge.py" -Destination "$stage/quickshare/quickshare-bridge.py" -Force
}
& "$PSScriptRoot/stage-offline-tap.ps1" -Bundle $TapBundle -Stage $stage | Out-Host
foreach($name in @('SOURCE-AVAILABILITY.md','THIRD-PARTY-NOTICES.md')){Copy-Item -LiteralPath "$repo/$name" -Destination $stage -Force}
foreach($name in @('INSTALLATION.md','RECOVERY.md')){Copy-Item -LiteralPath "$repo/docs/$name" -Destination $stage -Force}
Copy-Item -LiteralPath "$repo/docs/offline-tap" -Destination "$stage/offline-tap-reports" -Recurse
if(Test-Path -LiteralPath "$repo/docs/upstream-alignment"){Copy-Item -LiteralPath "$repo/docs/upstream-alignment" -Destination "$stage/upstream-alignment-reports" -Recurse}
Copy-Item -LiteralPath "$stage/BUILD-PROVENANCE.json" -Destination "$stage/BASE-BUILD-PROVENANCE.json"
@{installerVersion=$Version;sourceCommit=(& git -C $repo rev-parse HEAD).Trim();applicationCommit='642c5bb7601fa4a942eb447bfe6d7af33d5fc7cb';
  gate='NO-GO';runtimeBase=$RuntimeStage;tapBundle=(Get-FileHash "$TapBundle/bundle.json").Hash;
  shaderChanged=$false;runtimeDownload=$false;engineSource=$(if($Engine){'NekoDrop v2.6.6 patch-engine + existing discovery diagnostics'}else{'preserved runtime base'})}|ConvertTo-Json -Depth 5|Set-Content "$stage/BUILD-PROVENANCE.json" -Encoding UTF8
[IO.File]::WriteAllText("$stage/README-INSTALL.txt","AuroraDrop $Version - local candidate, NO-GO. Frozen Aurora rc.3 UI / Shader / default Arrival.mp3 and Completion.mp3. Upstream NekoDrop installer flow with offline TAP 9.27 security update; double-click Setup. Upstream Utilities retained; newer drivers are not silently downgraded. No runtime dependency download. Read upstream-alignment-reports. Clean offline installation and real-device acceptance remain Pending. OpenVPN issue replies and byte-identical toolchain reproduction are not release gates.")
. "$repo/installer/native-tools.ps1"
Assert-InstallPayload $stage | Out-Host
$iss=& "$PSScriptRoot/write-production-installer.ps1" -Stage $stage -OutDir $OutDir -Version $Version
& $Compiler /Q $iss
if($LASTEXITCODE){throw 'Installer compile failed'}
Compress-Archive -LiteralPath (Get-ChildItem -LiteralPath $stage|Select-Object -ExpandProperty FullName) -DestinationPath "$OutDir/AuroraDrop-v$Version-x64.zip"
$entries=@(Get-ChildItem -LiteralPath $stage -Recurse -File|ForEach-Object{@{path=$_.FullName.Substring($stage.Length+1).Replace('\','/');bytes=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
$entries|ConvertTo-Json -Depth 5|Set-Content "$OutDir/payload-manifest.json" -Encoding UTF8
Get-FileHash "$OutDir/AuroraDrop-v$Version-Setup-x64.exe","$OutDir/AuroraDrop-v$Version-x64.zip"
