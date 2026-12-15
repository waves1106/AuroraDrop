# SPDX-License-Identifier: GPL-2.0-only
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. "$PSScriptRoot/toolchain.ps1"
$tools=Initialize-Toolchain
$stage="$repo/build/stable/shell-package"
if(Test-Path $stage){throw 'Use fresh output'}
New-Item -ItemType Directory "$stage/driver" | Out-Null
Copy-Item "$repo/driver/regproxy/build/winawdl_regproxy.inf","$repo/driver/regproxy/build/winawdl_regproxy.dll" "$stage/driver"
& $tools.StampInf -f "$stage\driver\winawdl_regproxy.inf" -d 12/12/2026 -v '0.1.345.1'
if ($LASTEXITCODE) {throw 'StampInf failed'}
& $tools.Inf2Cat "/driver:$stage\driver" /os:10_X64 /uselocaltime | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Inf2Cat failed ($LASTEXITCODE)" }

'Explorer context menu (Windows 11 first level)'
$shellBuild = "$repo\build\shellext-stable"
New-Item -ItemType Directory -Force "$shellBuild\pkg\Assets" | Out-Null
& $tools.Cl /nologo /utf-8 /O2 /EHsc /W4 /WX /LD /MT "$repo\app\shellext\shell.cpp" "/Fo$shellBuild\\" "/Fe$shellBuild\nekodrop-shell.dll" `
  /link /DEF:"$repo\app\shellext\shell.def" shell32.lib ole32.lib shlwapi.lib advapi32.lib user32.lib | Out-Null
if ($LASTEXITCODE -ne 0) { throw "context menu DLL build failed ($LASTEXITCODE)" }
Copy-Item "$shellBuild\nekodrop-shell.dll" $stage
Copy-Item "$repo\installer\sparse\AppxManifest.xml" "$shellBuild\pkg\"
Copy-Item "$repo\app\assets\logo150.png" "$shellBuild\pkg\Assets\logo.png"
$makeAppx = Join-Path (Split-Path $tools.SignTool) 'makeappx.exe'
New-Item -ItemType Directory -Force "$stage\shell" | Out-Null
& $makeAppx pack /nv /d "$shellBuild\pkg" /p "$stage\shell\nekodrop-shell.msix"
if ($LASTEXITCODE) {throw 'MakeAppx failed'}
