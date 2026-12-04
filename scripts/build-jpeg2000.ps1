param([Parameter(Mandatory)][string]$OutDir,[string]$Source='')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. "$PSScriptRoot/toolchain.ps1";$tools=Initialize-Toolchain
$env:VSLANG='1033'
$OutDir=[IO.Path]::GetFullPath($OutDir);[void][IO.Directory]::CreateDirectory($OutDir)
$build=Join-Path $OutDir 'jpeg-build'
if(Test-Path -LiteralPath $build){throw 'Use a new JPEG build directory'}
if(-not $Source){
 $zip=Join-Path $OutDir 'openjpeg-2.5.4.zip'
 if(-not(Test-Path -LiteralPath $zip)){Invoke-WebRequest 'https://codeload.github.com/uclouvain/openjpeg/zip/refs/tags/v2.5.4' -OutFile $zip}
 if((Get-FileHash -LiteralPath $zip).Hash -ne '1048D084B89AC1587E3B0DCA00B863A757FED2BC1804C6355EB4BCE9090356B7'){throw 'OpenJPEG source checksum mismatch'}
 Expand-Archive -LiteralPath $zip -DestinationPath "$OutDir/jpeg-source"
 $Source="$OutDir/jpeg-source/openjpeg-2.5.4"
}
& $tools.CMake -S "$repo/app/jpeg2000" -B $build -G Ninja "-DCMAKE_MAKE_PROGRAM=$($tools.Ninja)" "-DCMAKE_C_COMPILER=$($tools.Cl)" "-DCMAKE_CXX_COMPILER=$($tools.Cl)" -DCMAKE_BUILD_TYPE=Release "-DOPENJPEG_SOURCE=$([IO.Path]::GetFullPath($Source).Replace('\','/'))"
if($LASTEXITCODE){throw 'JPEG configuration failed'}
& $tools.CMake --build $build --target AuroraJpeg2000
if($LASTEXITCODE){throw 'JPEG compilation failed'}
Copy-Item -LiteralPath "$build/bin/AuroraJpeg2000.dll" -Destination $OutDir
