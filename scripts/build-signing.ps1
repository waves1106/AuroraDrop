param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. "$PSScriptRoot/toolchain.ps1"
$tools=Initialize-Toolchain
[void][IO.Directory]::CreateDirectory($OutDir)
if(Test-Path -LiteralPath "$OutDir/AuroraSigning.dll"){throw 'Preserving existing signing helper; use a new output directory'}
& $tools.Cl /nologo /utf-8 /std:c++17 /O2 /EHsc /W4 /WX /LD /MT /DUNICODE /D_UNICODE "$repo/installer/signing/AuroraSigning.cpp" "/Fo$OutDir/AuroraSigning.obj" "/Fe$OutDir/AuroraSigning.dll" /link crypt32.lib wintrust.lib ole32.lib
if($LASTEXITCODE){throw 'Native signing helper compilation failed'}
