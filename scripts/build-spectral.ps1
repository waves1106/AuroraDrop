param([string]$OutDir='')
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
if(-not $OutDir){$OutDir=Join-Path $repo 'build/spectral'}
[void][IO.Directory]::CreateDirectory($OutDir)
. "$PSScriptRoot/toolchain.ps1"
$tools=Initialize-Toolchain
$winrt=Get-ChildItem "${env:ProgramFiles(x86)}/Windows Kits/10/Include" -Directory | Where-Object { Test-Path "$($_.FullName)/winrt/wrl/client.h" } | Sort-Object Name | Select-Object -Last 1
if(-not $winrt){throw "Windows SDK WRL headers missing"}
$env:INCLUDE += ";$($winrt.FullName)/winrt"
& $tools.Cl /nologo /utf-8 /std:c++17 /O2 /EHsc /W4 /WX /LD /MT /DUNICODE /D_UNICODE "$repo/app/spectral/Spectral.cpp" "$repo/app/spectral/SymphonyAudio.cpp" "/Fo$OutDir/" "/Fe$OutDir/AuroraSpectral.dll" /link d3d11.lib dxgi.lib dcomp.lib d3dcompiler.lib windowscodecs.lib ole32.lib user32.lib mfplat.lib mfreadwrite.lib mfuuid.lib
if($LASTEXITCODE){throw 'Aurora Spectral Engine compile failed'}
& $tools.Cl /nologo /utf-8 /std:c++17 /O2 /EHsc /W4 /WX /MT /DUNICODE /D_UNICODE "$repo/app/spectral/VisualLabLauncher.cpp" "/Fo$OutDir/VisualLabLauncher.obj" "/Fe$OutDir/AuroraDrop.VisualLab.exe" /link /SUBSYSTEM:WINDOWS user32.lib
if($LASTEXITCODE){throw 'Visual laboratory launcher compile failed'}
$fxc=Join-Path (Split-Path $tools.SignTool) 'fxc.exe'
if(-not (Test-Path $fxc)){throw 'Windows SDK fxc shader compiler missing'}
& $fxc /nologo /Ges /WX /O3 /T vs_5_0 /E VS /Fo "$OutDir/Spectral.vs.cso" "$repo/app/spectral/Spectral.hlsl"
if($LASTEXITCODE){throw 'Vertex shader compile failed'}
& $fxc /nologo /Ges /WX /O3 /T ps_5_0 /E PS /Fo "$OutDir/Spectral.ps.cso" "$repo/app/spectral/Spectral.hlsl"
if($LASTEXITCODE){throw 'Pixel shader compile failed'}
Write-Output "Spectral native output: $OutDir"
