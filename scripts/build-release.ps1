# Compile a new candidate without installing it. Runtime redistribution is a separate audit.
param([Parameter(Mandatory)][string]$RuntimeStage,[Parameter(Mandatory)][string]$Compiler,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$OutDir=[IO.Path]::GetFullPath($OutDir)
if(Test-Path -LiteralPath $OutDir){throw 'Preserving existing output; choose a new directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
$native=Join-Path $OutDir 'native';$client=Join-Path $OutDir 'client';$stage=Join-Path $OutDir 'stage'
& "$PSScriptRoot/build-spectral.ps1" -OutDir $native
dotnet publish "$repo/app/client/NekoDrop.csproj" -c Release --self-contained true -o $client "-p:AuroraNativeOutput=$native" "-p:PathMap=$repo=/_/src"
if($LASTEXITCODE){throw 'Client compilation failed'}
[void][IO.Directory]::CreateDirectory($stage)
$base=[IO.Path]::GetFullPath($RuntimeStage).TrimEnd('\')
foreach($f in Get-ChildItem -LiteralPath $base -Recurse -File){
  $relative=$f.FullName.Substring($base.Length+1)
  if($relative -like 'phase04-reports\*'){continue}
  if($relative -match '(?i)(aurora\.local\.json|selftest|ui-start|test-results)' -or $f.Extension -match '(?i)^\.(mp3|wav|m4a|pfx|p12|pem|key|log)$'){throw "Personal/development member in runtime: $relative"}
  $target=Join-Path $stage $relative;[void][IO.Directory]::CreateDirectory((Split-Path $target));Copy-Item -LiteralPath $f.FullName -Destination $target
}
Copy-Item -LiteralPath (Get-ChildItem -LiteralPath $client | Select-Object -ExpandProperty FullName) -Destination $stage -Recurse -Force
Copy-Item -LiteralPath "$native/AuroraDrop.VisualLab.exe" -Destination $stage -Force
foreach($name in @('install.ps1','uninstall.ps1','restore.ps1','restore.cmd','setup-tap.ps1','native-tools.ps1','preflight.ps1')){Copy-Item -LiteralPath "$repo/installer/$name" -Destination $stage -Force}
foreach($name in @('LICENSE','THIRD-PARTY-NOTICES.md','SOURCE-AVAILABILITY.md')){Copy-Item -LiteralPath "$repo/$name" -Destination $stage -Force}
Copy-Item -LiteralPath "$repo/docs/licenses" -Destination "$stage/licenses/aurora" -Recurse
Copy-Item -LiteralPath "$repo/docs/INSTALLATION.md","$repo/docs/RECOVERY.md" -Destination $stage
[IO.File]::WriteAllText("$stage/README-INSTALL.txt",'AuroraDrop 1.0.0 Aurora Symphony. Full installed runtime, not portable. Read INSTALLATION.md and RECOVERY.md. No demonstration audio is bundled. Local candidate only: redistribution gates are documented in SOURCE-AVAILABILITY.md.')
$version='1.0.0'
$iss=& "$PSScriptRoot/write-production-installer.ps1" -Stage $stage -OutDir $OutDir -Version $version
& $Compiler /Q $iss
if($LASTEXITCODE){throw 'Installer compilation failed'}
Compress-Archive -LiteralPath (Get-ChildItem -LiteralPath $stage | Select-Object -ExpandProperty FullName) -DestinationPath "$OutDir/AuroraDrop-v$version-x64.zip"
$entries=@(Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object {[pscustomobject]@{path=$_.FullName.Substring($stage.Length+1).Replace('\','/');length=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
$entries | ConvertTo-Json | Set-Content -LiteralPath "$OutDir/payload-manifest.json" -Encoding UTF8
Get-FileHash -LiteralPath "$OutDir/AuroraDrop-v$version-Setup-x64.exe","$OutDir/AuroraDrop-v$version-x64.zip"
