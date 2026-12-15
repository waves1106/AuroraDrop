# SPDX-License-Identifier: GPL-2.0-only
# Version/documentation-only release assembly over the accepted complete runtime.
param([Parameter(Mandatory)][string]$RuntimeStage,[Parameter(Mandatory)][string]$Client,
 [Parameter(Mandatory)][string]$Service,[Parameter(Mandatory)][string]$Compiler,
 [Parameter(Mandatory)][string]$OutDir)
throw 'AuroraDrop 1.1.0 is a source release. Windows installation and binary distribution are disabled.'
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Preserve all previous outputs; choose a fresh directory'}
$repo=Split-Path $PSScriptRoot -Parent
$version=([xml](Get-Content "$repo/app/client/NekoDrop.csproj" -Raw)).Project.PropertyGroup.Version
if($version -ne '1.0.2'){throw 'Only the approved 1.0.2 release version may be assembled'}
if(& git -C $repo status --porcelain){throw 'Commit release source before packaging'}
$commit=(& git -C $repo rev-parse HEAD).Trim()
$stage=Join-Path $OutDir 'stage'
[void][IO.Directory]::CreateDirectory($stage)
# Historical evidence stays in its original directory/source history. It is not
# copied into the current installed product and is never deleted or rewritten.
$skip=@('rc2-reports','rc3-reports','offline-tap-reports','upstream-alignment-reports',
 'BASE-BUILD-PROVENANCE.json','BUILD-PROVENANCE.json','README-INSTALL.txt')
foreach($item in Get-ChildItem -LiteralPath $RuntimeStage){
 if($item.Name -in $skip -or $item.Extension -in @('.pdb','.exp','.lib')){continue}
 if($item.Name -eq 'Sounds'){
  [void][IO.Directory]::CreateDirectory("$stage/Sounds")
  foreach($sound in Get-ChildItem -LiteralPath $item.FullName -File){
   if($sound.Name -eq 'Arrival.mp3'){continue} # Unlicensed recording stays local.
   Copy-Item -LiteralPath $sound.FullName -Destination "$stage/Sounds"
  }
 }else{Copy-Item -LiteralPath $item.FullName -Destination $stage -Recurse}
}
$seen=@{}
foreach($root in @($Service,$Client)){
 foreach($file in Get-ChildItem -LiteralPath $root -Recurse -File){
  $relative=$file.FullName.Substring($root.Length+1)
  $hash=(Get-FileHash -LiteralPath $file.FullName).Hash
  if($seen.ContainsKey($relative) -and $seen[$relative] -ne $hash){throw "Shared publish conflict: $relative"}
  $seen[$relative]=$hash
  $target=Join-Path $stage $relative
  # Framework/dependency/native binaries must match the accepted runtime.
  if((Test-Path -LiteralPath $target) -and $relative -notmatch '^(nekodrop|NekoDropService)\.(exe|dll|deps\.json|runtimeconfig\.json)$' -and
     $relative -ne 'Sounds\REQUESTED-AUDIO-NOTICE.md' -and (Get-FileHash -LiteralPath $target).Hash -ne $hash){throw "Unapproved dependency/resource change: $relative"}
 }
}
foreach($root in @($Service,$Client)){
 Copy-Item -LiteralPath (Get-ChildItem -LiteralPath $root|Select-Object -ExpandProperty FullName) -Destination $stage -Recurse -Force
}
foreach($name in @('THIRD-PARTY-NOTICES.md','SOURCE-AVAILABILITY.md')){Copy-Item -LiteralPath "$repo/$name" -Destination $stage -Force}
foreach($name in @('INSTALLATION.md','RECOVERY.md','RELEASE-NOTES.md','KNOWN-ISSUES.md')){Copy-Item -LiteralPath "$repo/docs/$name" -Destination $stage -Force}
[IO.File]::WriteAllText("$stage/README-INSTALL.txt","AuroraDrop 1.0.2 - Aurora Harmony. Double-click Setup for offline TAP 9.27.0 and Utilities; no dependency website or PowerShell command is needed. This ZIP is a full runtime, not portable. The public release uses the existing original CC0 arrival sound and haruudu completion. Custom audio import remains available. The HomePod recording is not distributed. Read INSTALLATION.md, KNOWN-ISSUES.md and the audio notices.")
@{version='1.0.2';codename='Aurora Harmony';sourceCommit=$commit;
 acceptedCandidateCommit='0ae2e39b2093628a17bb7cebcfa6ac55d5b4982b';
 manualAcceptance='Developer Manual Acceptance: 37/37 PASS (reported)';
 publicationStatus='Stable public release; maintainer authorized CC0 arrival substitution';
 approvedChanges=@('version metadata','About release text','release packaging/documentation','public CC0 arrival substitution');
 shaderChanged=$false;protocolChanged=$false;defaultAudioChanged='Public arrival only; completion unchanged';runtimeDependencyDownload=$false}|
 ConvertTo-Json -Depth 4|Set-Content -LiteralPath "$stage/BUILD-PROVENANCE.json" -Encoding UTF8
. "$repo/installer/native-tools.ps1"
Assert-InstallPayload $stage|Out-Host
$iss=& "$PSScriptRoot/write-production-installer.ps1" -Stage $stage -OutDir $OutDir -Version $version
& $Compiler /Q $iss
if($LASTEXITCODE){throw 'Final installer compile failed'}
Compress-Archive -LiteralPath (Get-ChildItem -LiteralPath $stage|Select-Object -ExpandProperty FullName) -DestinationPath "$OutDir/AuroraDrop-v1.0.2-x64.zip"
Get-FileHash "$OutDir/AuroraDrop-v1.0.2-Setup-x64.exe","$OutDir/AuroraDrop-v1.0.2-x64.zip"
