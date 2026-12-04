param([Parameter(Mandatory)][string]$Native,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
if(Test-Path -LiteralPath $OutDir){throw 'Use a new JPEG test directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
. "$PSScriptRoot/toolchain.ps1";$tools=Initialize-Toolchain;$env:VSLANG='1033'
& $tools.CMake --build "$Native/jpeg-build" --target JpegFixtures
if($LASTEXITCODE){throw 'Fixture builder failed'}
& "$Native/jpeg-build/bin/JpegFixtures.exe" $OutDir
if($LASTEXITCODE){throw 'Fixture creation failed'}
dotnet publish "$repo/tests/Jpeg2000/JpegTests.csproj" -c Release -o "$OutDir/runner" --self-contained true
if($LASTEXITCODE){throw 'JPEG test build failed'}
Copy-Item -LiteralPath "$Native/AuroraJpeg2000.dll" -Destination "$OutDir/runner"
& "$OutDir/runner/JpegTests.exe" $OutDir
if($LASTEXITCODE){throw 'JPEG regression failed'}
