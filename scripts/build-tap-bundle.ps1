# SPDX-License-Identifier: GPL-2.0-only
# A plainly marked derivative of OpenVPN's NSIS installer. Driver SYS/CAT/INF
# stay byte-identical to the official 9.27.0 Windows 10 release.
param([Parameter(Mandatory)][string]$TapSource,[Parameter(Mandatory)][string]$DriverRoot,
      [Parameter(Mandatory)][string]$ToolsRoot,[Parameter(Mandatory)][string]$MakeNsis,
      [Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Use a fresh output directory'}
$build=Join-Path $OutDir 'nsis';$bundle=Join-Path $OutDir 'tap';$image=Join-Path $OutDir 'image'
[void][IO.Directory]::CreateDirectory($build);[void][IO.Directory]::CreateDirectory("$bundle/driver");[void][IO.Directory]::CreateDirectory("$image/amd64");[void][IO.Directory]::CreateDirectory("$image/include")
Copy-Item "$TapSource/installer/*" $build
foreach($name in @('OemVista.inf','tap0901.sys','tap0901.cat')){
 Copy-Item -LiteralPath (Join-Path "$DriverRoot/amd64" $name) -Destination "$image/amd64"
 Copy-Item -LiteralPath (Join-Path "$DriverRoot/amd64" $name) -Destination "$bundle/driver"
}
Copy-Item "$DriverRoot/include/tap-windows.h" "$image/include"
Copy-Item "$ToolsRoot/devcon/tapinstall.exe" "$bundle/tapinstall.exe"
Copy-Item "$ToolsRoot/tapctl/tapctl.exe" "$bundle/tapctl.exe"
Copy-Item "$ToolsRoot/LICENSE-DevCon.txt","$ToolsRoot/LICENSE-tapctl.txt" $bundle
Copy-Item -LiteralPath (Join-Path (Split-Path $MakeNsis -Parent) 'COPYING') -Destination "$bundle/LICENSE-NSIS.txt"
$license=(Get-Content "$TapSource/COPYING" -Raw)+"`r`n"+(Get-Content "$TapSource/COPYRIGHT.GPL" -Raw)
[IO.File]::WriteAllText("$image/license.txt",$license)
[IO.File]::WriteAllText("$bundle/LICENSE-TAP.txt",$license)
$original=Get-Content "$TapSource/installer/tap-windows6.nsi" -Raw
$script=$original
# Architecture matches AuroraDrop's x64-only supported runtime.
$script=[regex]::Replace($script,'(?s)\$\{ElseIf\} \$\{RunningArm64\}.*?(?=\$\{EndIf\}\s*SectionEnd)','')
# Utilities are retained, but do not expose a delete-ALL-adapters batch/shortcut.
$script=[regex]::Replace($script,'(?s)Section /o "TAP Utilities" SecTAPUtilities.*?SectionEnd',@'
Section /o "TAP Utilities" SecTAPUtilities
  SetOutPath "$INSTDIR\bin"
  File "${DEVCON64}"
SectionEnd
'@)
# A shared kernel driver is deliberately retained on AuroraDrop rollback or
# uninstall. Device removal is exclusively GUID+PnP+ownership based in PowerShell.
$script=[regex]::Replace($script,'(?m)^!insertmacro MUI_UNPAGE_.*\r?\n','')
$script=[regex]::Replace($script,'(?s)\t; Create uninstaller.*?(?=\r?\nSectionEnd)','')
$script=[regex]::Replace($script,'(?s)Function un\.onInit.*$','')
$script=$script.Replace('Name "${PRODUCT_NAME} ${PRODUCT_VERSION}-I${PRODUCT_TAP_WIN_BUILD}"','Name "${PRODUCT_NAME} ${PRODUCT_VERSION} - AuroraDrop source-built offline repack"')
$script=$script.Replace('MessageBox MB_OK "An error occurred installing the TAP device driver."',"SetErrorLevel 1`r`n`t`t`tAbort")
[IO.File]::WriteAllText("$build/tap-windows6.nsi",$script,[Text.UTF8Encoding]::new($false))
$arguments=@('/V2',('/DDEVCON64='+[IO.Path]::GetFullPath("$bundle/tapinstall.exe")),'/DDEVCON_BASENAME=tapinstall.exe',('/DOUTPUT='+[IO.Path]::GetFullPath("$bundle/tap-windows.exe")),('/DIMAGE='+[IO.Path]::GetFullPath($image)))
foreach($line in Get-Content "$TapSource/version.m4"){
 if($line -match '^define\(\[(\w+)\],\s*\[(.*)\]\)'){$arguments+='/D'+$Matches[1]+'='+$Matches[2]}
}
$arguments+="$build/tap-windows6.nsi"
Push-Location $build
try{& $MakeNsis @arguments;if($LASTEXITCODE){throw 'Upstream-derived NSIS build failed'}}finally{Pop-Location}
$files=@(Get-ChildItem -LiteralPath $bundle -Recurse -File|ForEach-Object{
 @{path=$_.FullName.Substring($bundle.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName).Hash;bytes=$_.Length}
})
@{version='9.27.0.0';identity='AuroraDrop source-built derivative; not an OpenVPN-signed installer';
 source='OpenVPN/tap-windows6 tag 9.27.0';driverUnmodified=$true;globalUninstallRemoved=$true;
 buildRecipe='scripts/build-tap-bundle.ps1';files=$files}|ConvertTo-Json -Depth 6|Set-Content "$bundle/bundle.json" -Encoding UTF8
Get-Item "$bundle/tap-windows.exe"|Select-Object FullName,Length
