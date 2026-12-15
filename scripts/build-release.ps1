# Compile a new candidate without installing it. Runtime redistribution is a separate audit.
param([Parameter(Mandatory)][string]$RuntimeStage,[Parameter(Mandatory)][string]$Compiler,[Parameter(Mandatory)][string]$OutDir,[string]$FrozenNative='',[string]$OpenJpegSource='', [Parameter(Mandatory)][string]$TapBundle)
throw 'AuroraDrop 1.1.0 is a source release. Windows installation and binary distribution are disabled.'
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
$OutDir=[IO.Path]::GetFullPath($OutDir)
if(Test-Path -LiteralPath $OutDir){throw 'Preserving existing output; choose a new directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
$native=Join-Path $OutDir 'native';$client=Join-Path $OutDir 'client';$stage=Join-Path $OutDir 'stage'
if($FrozenNative){
 & git -C $repo diff --quiet dee364a402c3f81fb09f8bda47a0d0307e080cdf -- app/spectral installer/signing scripts/build-spectral.ps1 scripts/build-signing.ps1
 if($LASTEXITCODE){throw 'Frozen native source differs from the accepted Phase 07.1 baseline'}
 [void][IO.Directory]::CreateDirectory($native)
 foreach($name in @('AuroraSpectral.dll','AuroraDrop.VisualLab.exe','Spectral.ps.cso','Spectral.vs.cso','AuroraSigning.dll')){Copy-Item -LiteralPath (Join-Path $FrozenNative $name) -Destination $native}
}else{
 & "$PSScriptRoot/build-spectral.ps1" -OutDir $native
 & "$PSScriptRoot/build-signing.ps1" -OutDir $native
}
& "$PSScriptRoot/build-jpeg2000.ps1" -OutDir $native -Source $OpenJpegSource
dotnet publish "$repo/app/client/NekoDrop.csproj" -c Release --self-contained true -o $client "-p:AuroraNativeOutput=$native" "-p:PathMap=$repo=/_/src"
if($LASTEXITCODE){throw 'Client compilation failed'}
[void][IO.Directory]::CreateDirectory($stage)
$base=[IO.Path]::GetFullPath($RuntimeStage).TrimEnd('\')
foreach($f in Get-ChildItem -LiteralPath $base -Recurse -File){
  $relative=$f.FullName.Substring($base.Length+1)
  if($relative -like 'phase04-reports\*'){continue}
  # Replace any historical TAP installer only with the explicitly pinned bundle.
  if($relative -in @('tap-windows.exe','CoreJ2K.dll','CoreJ2K.Windows.dll') -or $relative.StartsWith('tap\',[StringComparison]::OrdinalIgnoreCase)){continue}
  # Do not copy the SDK packaging/signing tool group. Preserve the sparse package.
  if($relative.StartsWith('shell\',[StringComparison]::OrdinalIgnoreCase) -and $relative -ine 'shell\nekodrop-shell.msix'){continue}
  # Default MP3s and fallback WAVs are product resources, not private audio.
  # Always take them from the tracked source via the new client publish below.
  if($f.Extension -match '(?i)^\.(mp3|wav|m4a)$'){
    $soundSource = switch ($relative.ToLowerInvariant()) {
      'sounds\arrival.mp3' { "$repo/app/assets/sounds/requested/Arrival.mp3" }
      'sounds\completion.mp3' { "$repo/app/assets/sounds/requested/Completion.mp3" }
      'sounds\arrival.wav' { "$repo/app/assets/sounds/Arrival.wav" }
      'sounds\completion.wav' { "$repo/app/assets/sounds/Completion.wav" }
      default { $null }
    }
    if(-not $soundSource -or -not(Test-Path -LiteralPath $soundSource) -or
       (Get-FileHash -LiteralPath $f.FullName).Hash -ne (Get-FileHash -LiteralPath $soundSource).Hash){throw "Unrecognized audio resource in runtime: $relative"}
    continue
  }
  if($relative -match '(?i)(aurora\.local\.json|selftest|ui-start|test-results)' -or $f.Extension -match '(?i)^\.(pfx|p12|pem|key|log)$'){throw "Private/development member in runtime: $relative"}
  $target=Join-Path $stage $relative;[void][IO.Directory]::CreateDirectory((Split-Path $target));Copy-Item -LiteralPath $f.FullName -Destination $target
}
foreach($file in Get-ChildItem -LiteralPath $client -Recurse -File){if($file.Name -match '(?i)(selftest|ui-start|test-results|aurora\.local\.json)'){throw 'Test/private output in clean client publish'}}
Copy-Item -LiteralPath (Get-ChildItem -LiteralPath $client | Select-Object -ExpandProperty FullName) -Destination $stage -Recurse -Force
Copy-Item -LiteralPath "$native/AuroraDrop.VisualLab.exe" -Destination $stage -Force
Copy-Item -LiteralPath "$native/AuroraSigning.dll" -Destination $stage
foreach($name in @('install.ps1','uninstall.ps1','restore.ps1','restore.cmd','setup-tap.ps1','native-tools.ps1','preflight.ps1','native-signing.ps1')){Copy-Item -LiteralPath "$repo/installer/$name" -Destination $stage -Force}
foreach($name in @('LICENSE','THIRD-PARTY-NOTICES.md','SOURCE-AVAILABILITY.md')){Copy-Item -LiteralPath "$repo/$name" -Destination $stage -Force}
foreach($file in Get-ChildItem -LiteralPath "$repo/docs/licenses" -Recurse -File){
 if($file.Name -like 'CoreJ2K*' -or $file.Name -like 'TAP-*'){continue}
 $relative=$file.FullName.Substring(("$repo/docs/licenses").Length+1)
 $destination=Join-Path "$stage/licenses/aurora" $relative;[void][IO.Directory]::CreateDirectory((Split-Path $destination));Copy-Item -LiteralPath $file.FullName -Destination $destination
}
Copy-Item -LiteralPath "$repo/docs/INSTALLATION.md","$repo/docs/RECOVERY.md" -Destination $stage
& "$PSScriptRoot/stage-offline-tap.ps1" -Bundle $TapBundle -Stage $stage
$sourceCommit=(& git -C $repo rev-parse HEAD).Trim()
if($LASTEXITCODE){throw 'Source commit lookup failed'}
@{sourceCommit=$sourceCommit;sourceUrl="https://github.com/waves1106/AuroraDrop/tree/$sourceCommit";publicationStatus='internal candidate; see SOURCE-AVAILABILITY.md';sdkSigningToolsBundled=$false} | ConvertTo-Json | Set-Content -LiteralPath "$stage/BUILD-PROVENANCE.json" -Encoding UTF8
$version=([xml](Get-Content "$repo/app/client/NekoDrop.csproj" -Raw)).Project.PropertyGroup.Version | Where-Object {$_} | Select-Object -First 1
[IO.File]::WriteAllText("$stage/README-INSTALL.txt","AuroraDrop $version Aurora Symphony. Full installed runtime, not portable. Double-click Setup for bundled offline dependencies. Default startup/arrival: HomePod; default completion: haruudu. Read INSTALLATION.md and RECOVERY.md. No SDK signing tools are bundled. See SOURCE-AVAILABILITY.md for corresponding source and separate audio notices.")
Copy-Item -LiteralPath "$repo/scripts/Start-AuroraDrop-Setup.ps1" -Destination $OutDir
$iss=& "$PSScriptRoot/write-production-installer.ps1" -Stage $stage -OutDir $OutDir -Version $version
& $Compiler /Q $iss
if($LASTEXITCODE){throw 'Installer compilation failed'}
Compress-Archive -LiteralPath (Get-ChildItem -LiteralPath $stage | Select-Object -ExpandProperty FullName) -DestinationPath "$OutDir/AuroraDrop-v$version-x64.zip"
$entries=@(Get-ChildItem -LiteralPath $stage -Recurse -File | ForEach-Object {[pscustomobject]@{path=$_.FullName.Substring($stage.Length+1).Replace('\','/');length=$_.Length;sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
$entries | ConvertTo-Json | Set-Content -LiteralPath "$OutDir/payload-manifest.json" -Encoding UTF8
Get-FileHash -LiteralPath "$OutDir/AuroraDrop-v$version-Setup-x64.exe","$OutDir/AuroraDrop-v$version-x64.zip"
