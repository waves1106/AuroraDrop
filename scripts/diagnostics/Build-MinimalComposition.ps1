param([Parameter(Mandatory)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputDirectory){throw 'Use a new output directory; previous evidence is preserved.'}
$output=[IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $output | Out-Null
. (Join-Path $PSScriptRoot '../toolchain.ps1')
$tool=Initialize-Toolchain
$sdk=Get-ChildItem 'C:/Program Files (x86)/Windows Kits/10/Include' -Directory |
    Where-Object {Test-Path "$($_.FullName)/winrt/wrl/client.h"} | Sort-Object Name | Select-Object -Last 1
if(!$sdk){throw 'Windows SDK WRL headers not found'}
$env:INCLUDE+=";$($sdk.FullName)/winrt"
& $tool.Cl /nologo /std:c++17 /EHsc /W4 /WX /O2 /MT "$PSScriptRoot/MinimalComposition.cpp" "/Fo$output/minimal.obj" "/Fe$output/MinimalComposition.exe" /link d3d11.lib dxgi.lib dcomp.lib user32.lib ole32.lib
if($LASTEXITCODE){throw 'MinimalComposition compilation failed'}
Copy-Item -LiteralPath "$PSScriptRoot/MinimalComposition.cpp" -Destination "$output/MinimalComposition.cpp"
Get-FileHash "$output/MinimalComposition.exe","$output/MinimalComposition.cpp" -Algorithm SHA256 |
    Select-Object Path,Hash | ConvertTo-Json | Set-Content -LiteralPath "$output/BUILD.json"
