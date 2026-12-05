param([Parameter(Mandatory)][string]$RuntimeStage,[Parameter(Mandatory)][string]$Client,[Parameter(Mandatory)][string]$Native,[Parameter(Mandatory)][string]$Compiler,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
if(Test-Path -LiteralPath $OutDir){throw 'Choose a new output directory; previous candidates are preserved'}
[void][IO.Directory]::CreateDirectory($OutDir)
$stage=Join-Path $OutDir 'stage'
Copy-Item -LiteralPath $RuntimeStage -Destination $stage -Recurse
# The accepted base remains available for every overwritten staging member.
Copy-Item -LiteralPath (Get-ChildItem -LiteralPath $Client | Select-Object -ExpandProperty FullName) -Destination $stage -Recurse -Force
foreach($name in @('AuroraSpectral.dll','Spectral.ps.cso','Spectral.vs.cso')){Copy-Item -LiteralPath (Join-Path $Native $name) -Destination $stage -Force}
python "$PSScriptRoot/patch-discovery.py" "$stage/airdrop"
if($LASTEXITCODE){throw 'Discovery patch failed'}
foreach($name in @('Arrival.wav','Completion.wav','LICENSE.txt')){if(-not(Test-Path -LiteralPath "$stage/Sounds/$name")){throw "Missing default sound: $name"}}
$sourceManifest=@(Get-ChildItem "$repo/app","$repo/installer","$repo/scripts" -Recurse -File | Where-Object {$_.FullName -notmatch '[\\/](bin|obj|__pycache__)[\\/]' -and $_.Extension -ne '.pyc'} | ForEach-Object {@{path=$_.FullName.Substring($repo.Length+1);sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}})
@{sourceBase=(& git -C $repo rev-parse HEAD);publicationStatus='P0 BLOCKED - local candidate only';sourceFiles=$sourceManifest;runtimeBase=$RuntimeStage} | ConvertTo-Json -Depth 5 | Set-Content "$OutDir/source-manifest.json" -Encoding utf8
@{publicationStatus='P0 BLOCKED';candidate='1.0.2-rc.1';sourceManifestSHA256=(Get-FileHash "$OutDir/source-manifest.json").Hash} | ConvertTo-Json | Set-Content "$stage/BUILD-PROVENANCE.json" -Encoding utf8
Copy-Item "$repo/scripts/Start-AuroraDrop-Setup.ps1" $OutDir
$version='1.0.2-rc.1'
$iss=& "$PSScriptRoot/write-production-installer.ps1" -Stage $stage -OutDir $OutDir -Version $version
& $Compiler /Q $iss
if($LASTEXITCODE){throw 'Installer compile failed'}
Compress-Archive -LiteralPath (Get-ChildItem $stage | Select-Object -ExpandProperty FullName) -DestinationPath "$OutDir/AuroraDrop-v$version-x64.zip"
Get-ChildItem $stage -Recurse -File | ForEach-Object {@{path=$_.FullName.Substring($stage.Length+1);sha256=(Get-FileHash -LiteralPath $_.FullName).Hash}} | ConvertTo-Json | Set-Content "$OutDir/payload-manifest.json" -Encoding utf8
Get-FileHash "$OutDir/AuroraDrop-v$version-Setup-x64.exe","$OutDir/AuroraDrop-v$version-x64.zip" | Format-List | Out-File "$OutDir/SHA256SUMS.txt"
