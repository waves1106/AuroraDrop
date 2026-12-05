# SPDX-License-Identifier: GPL-2.0-only
# Build public-source user-mode tools; never execute a device-changing command.
param([Parameter(Mandatory)][string]$DevconSource,[Parameter(Mandatory)][string]$OpenVpnSource,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Use a fresh output directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
Copy-Item -LiteralPath "$DevconSource/LICENSE" -Destination "$OutDir/LICENSE-DevCon.txt"
Copy-Item -LiteralPath "$OpenVpnSource/COPYING" -Destination "$OutDir/LICENSE-tapctl.txt"
. "$PSScriptRoot/toolchain.ps1"; $tools=Initialize-Toolchain
$dev=Join-Path $OutDir 'devcon';$tap=Join-Path $OutDir 'tapctl'
[void][IO.Directory]::CreateDirectory($dev);[void][IO.Directory]::CreateDirectory($tap)
Copy-Item "$DevconSource/setup/devcon/*" $dev
Push-Location $dev
try{
 & mc.exe -U msg.mc
 if($LASTEXITCODE){throw 'DevCon message compilation failed'}
 & rc.exe /nologo /fo devcon.res devcon.rc
 if($LASTEXITCODE){throw 'DevCon resources failed'}
 & $tools.Cl /nologo /O2 /MT /DUNICODE /D_UNICODE devcon.cpp cmds.cpp dump.cpp devcon.res /Fe:tapinstall.exe /link advapi32.lib kernel32.lib ntdll.lib ole32.lib setupapi.lib shell32.lib user32.lib
 if($LASTEXITCODE){throw 'DevCon compilation failed'}
}finally{Pop-Location}
Copy-Item "$OpenVpnSource/src/tapctl/*" $tap
# Exact generated build configuration, distributed alongside the full sources.
$config="#define PACKAGE_NAME `"OpenVPN tapctl`"`n#define PACKAGE_VERSION `"2.6.10`"`n#define OPENVPN_VERSION_RESOURCE 2,6,10,0`n#define TAP_WIN_COMPONENT_ID `"tap0901`"`n"
[IO.File]::WriteAllText("$tap/config.h",$config)
Push-Location $tap
try{
 & rc.exe /nologo /d HAVE_CONFIG_H /i . /fo tapctl.res tapctl_resources.rc
 if($LASTEXITCODE){throw 'tapctl resources failed'}
 & $tools.Cl /nologo /O2 /MT /D_UNICODE /DUNICODE /DHAVE_CONFIG_H /D_WIN32_WINNT=0x0600 /I . main.c tap.c error.c tapctl.res /Fe:tapctl.exe /link advapi32.lib ole32.lib setupapi.lib newdev.lib
 if($LASTEXITCODE){throw 'tapctl compilation failed'}
 $admin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
 if($admin){
  $probe=Start-Process -FilePath "$tap/tapctl.exe" -ArgumentList 'help' -PassThru -Wait -WindowStyle Hidden -RedirectStandardOutput "$tap/help.txt" -RedirectStandardError "$tap/help-errors.txt"
  if($probe.ExitCode){throw 'tapctl help smoke check failed'}
 }else{'Pending: upstream tapctl manifest requires elevation, no host elevation requested for a build.'|Set-Content "$tap/help-pending.txt"}
}finally{Pop-Location}
Get-FileHash "$dev/tapinstall.exe","$tap/tapctl.exe"
