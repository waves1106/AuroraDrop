# SPDX-License-Identifier: GPL-2.0-only
# Use a VS x64 Native Tools shell. Supply a compatible x64 /MT build of libusb.
param([Parameter(Mandatory)][string]$Libusb,[Parameter(Mandatory)][string]$OutFile,
 [string]$Objects=$PSScriptRoot,[string]$Linker='link.exe')
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutFile){throw 'Choose a fresh output path'}
& $Linker /nologo /machine:x64 /incremental:no /subsystem:console /Brepro "/out:$OutFile" (Join-Path $Objects 'winawdl_radio.cpp.obj') (Join-Path $Objects 'devourer.lib') $Libusb setupapi.lib kernel32.lib user32.lib gdi32.lib winspool.lib shell32.lib ole32.lib oleaut32.lib uuid.lib comdlg32.lib advapi32.lib
if($LASTEXITCODE){throw 'Relink failed'}
Get-FileHash -Algorithm SHA256 -LiteralPath $OutFile