# Authoritative branding/generation for full builds and installer-only hotfixes.
param([Parameter(Mandatory=$true)][string]$Stage,
      [Parameter(Mandatory=$true)][string]$OutDir,
      [Parameter(Mandatory=$true)][string]$Version)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
if ($Version -notmatch '^\d+\.\d+\.\d+(-[a-z0-9.]+)?$') { throw 'Invalid installer version' }
$destination=Join-Path $OutDir 'AuroraDrop.iss'
if(Test-Path -LiteralPath $destination){throw "Preserving existing ISS: $destination"}
$iss=Get-Content -LiteralPath "$repo/installer/nekodrop.iss" -Raw
$macro = [regex]'(?m)^#define\s+AppVersion\s+"[^"]+"\s*$'
if ($macro.Matches($iss).Count -ne 1) { throw 'Missing or ambiguous AppVersion' }
$iss=$macro.Replace($iss,('#define AppVersion "'+$Version+'"'+[Environment]::NewLine))
$iss=$iss.Replace('AppVersion={#AppVersion}',('AppVersion={#AppVersion}'+"`r`n"+'AppVerName=AuroraDrop {#AppVersion}'+"`r`n"+'VersionInfoVersion='+($Version.Split('-')[0])+'.0'+"`r`n"+'VersionInfoProductVersion='+($Version.Split('-')[0])+'.0'+"`r`n"+'VersionInfoProductTextVersion='+$Version+"`r`n"+'VersionInfoTextVersion='+$Version))
$iss=$iss.Replace('AppName=nekodrop','AppName=AuroraDrop').Replace('AppPublisher=nekodrop project','AppPublisher=AuroraDrop - Based on nekodrop')
$iss=$iss.Replace('DefaultDirName={autopf}\nekodrop','DefaultDirName={autopf}\AuroraDrop').Replace('AppId={{6C1F2E7A-4B8E-4E57-9C61-5E2B1D0A9F31}','AppId={{AB3B5808-BC3D-40BC-9492-497A9A141A04}')
$iss=$iss.Replace('OutputBaseFilename=nekodrop-{#AppVersion}-setup','OutputBaseFilename=AuroraDrop-v{#AppVersion}-Setup-x64').Replace('OutputDir=..\build',"OutputDir=$OutDir")
$iss=$iss.Replace('..\build\stage\',([IO.Path]::GetFullPath($Stage)+'\')).Replace('SetupIconFile=../app/assets/nekodrop.ico',"SetupIconFile=$repo/app/assets/auroradrop.ico")
$iss=$iss.Replace('#include "native-lifecycle.iss"',('#include "'+$repo+'/installer/native-lifecycle.iss"'))
$iss=$iss.Replace('Name: "{autoprograms}\nekodrop','Name: "{autoprograms}\AuroraDrop').Replace('Name: "{autodesktop}\nekodrop','Name: "{autodesktop}\AuroraDrop')
$messages=[regex]::Match($iss,'(?s)\[CustomMessages\].*?(?=\[Tasks\])').Value
$iss=$iss.Replace($messages,$messages.Replace('nekodrop','AuroraDrop').Replace('AuroraDrop AirDrop','nekodrop AirDrop'))
foreach($lang in @('ChineseSimplified.isl','ChineseTraditional.isl')) {$iss=$iss.Replace('MessagesFile: "'+$lang+'"','MessagesFile: "'+$repo+'/installer/'+$lang+'"')}
[IO.File]::WriteAllText($destination,$iss,[Text.UTF8Encoding]::new($true))
return $destination
