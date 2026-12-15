# SPDX-License-Identifier: GPL-2.0-only
# Elevate before selecting TEMP. Default mode checks prerequisites only.
param([Parameter(Mandatory)][string]$Setup,[string]$Target="$env:ProgramFiles\AuroraDrop",[string]$WorkDir='',[switch]$Install,[switch]$AllowServiceSwitch,[switch]$AllowTapRepair)
throw 'System deployment is unavailable in the AuroraDrop 1.1.0 source release.'
$ErrorActionPreference='Stop'
$Setup=[IO.Path]::GetFullPath($Setup);$Target=[IO.Path]::GetFullPath($Target)
if(-not(Test-Path -LiteralPath $Setup -PathType Leaf)){throw 'Setup executable is missing'}
if(-not $WorkDir){$WorkDir=Join-Path (Split-Path $Setup) ('AuroraDrop-Setup-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))}
$WorkDir=[IO.Path]::GetFullPath($WorkDir)
$native=Join-Path $env:windir $(if([Environment]::Is64BitProcess){'System32\WindowsPowerShell\v1.0\powershell.exe'}else{'Sysnative\WindowsPowerShell\v1.0\powershell.exe'})
$admin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if(-not $admin -or -not [Environment]::Is64BitProcess){
 function Quote-PS([string]$s){"'"+$s.Replace("'","''")+"'"}
 $command='& '+(Quote-PS $PSCommandPath)+' -Setup '+(Quote-PS $Setup)+' -Target '+(Quote-PS $Target)+' -WorkDir '+(Quote-PS $WorkDir)
 if($Install){$command+=' -Install'}
 if($AllowServiceSwitch){$command+=' -AllowServiceSwitch'}
 if($AllowTapRepair){$command+=' -AllowTapRepair'}
 $options=@{FilePath=$native;ArgumentList=('-NoProfile -ExecutionPolicy Bypass -EncodedCommand '+[Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command)));Wait=$true;PassThru=$true;WindowStyle='Hidden'}
 if(-not $admin){$options.Verb='RunAs'}
 $process=Start-Process @options;exit $process.ExitCode
}
if(Test-Path -LiteralPath $WorkDir){throw 'Use a fresh launcher work directory; existing files are preserved'}
$cursor=Split-Path $WorkDir -Parent
while($cursor){if((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Reparse-point work directory refused'};$cursor=Split-Path $cursor -Parent}
$temp=Join-Path $WorkDir 'temp';[void][IO.Directory]::CreateDirectory($temp)
& "$env:windir/System32/icacls.exe" $temp /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-File -LiteralPath "$WorkDir/temp-acl.txt"
if($LASTEXITCODE){throw 'Failed to secure the new temporary root'}
$env:TEMP=$temp;$env:TMP=$temp
if([IO.Path]::GetTempPath().TrimEnd('\') -ine $temp){throw 'Elevated temporary path validation failed'}
if($Install){
 $bootstrap=Join-Path $PSScriptRoot 'Bootstrap'
 if(-not(Test-Path -LiteralPath (Join-Path $bootstrap 'native-tools.ps1'))){throw 'Setup bootstrap files are missing; use the complete candidate delivery folder'}
 $decision=& (Join-Path $PSScriptRoot 'Setup-Prerequisites.ps1') -Target $Target -Bootstrap $bootstrap
 if($decision -contains 'ALLOW_SERVICE_SWITCH'){$AllowServiceSwitch=$true}
 if($decision -contains 'ALLOW_TAP_REPAIR'){$AllowTapRepair=$true}
}
$arguments=@('/SP-','/NORESTART','/NOCLOSEAPPLICATIONS','/NOFORCECLOSEAPPLICATIONS','/NORESTARTAPPLICATIONS',('/DIR="'+$Target+'"'),('/AURORATEMPROOT="'+$temp+'"'),('/LOG="'+$WorkDir+'\setup.log"'))
if($AllowServiceSwitch){$arguments+='/ALLOWNEKODROPSWITCH'}
if($AllowTapRepair){$arguments+='/ALLOWTAPREPAIR'}
if(-not $Install){$arguments+=@('/AURORACHECKONLY','/VERYSILENT','/SUPPRESSMSGBOXES')}
@{setup=$Setup;sha256=(Get-FileHash -LiteralPath $Setup).Hash;target=$Target;actualTemp=[IO.Path]::GetTempPath();process64=[Environment]::Is64BitProcess;elevated=$admin;install=[bool]$Install;arguments=$arguments} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$WorkDir/launcher.json" -Encoding UTF8
$window=if($Install){'Normal'}else{'Hidden'}
$process=Start-Process -FilePath $Setup -ArgumentList $arguments -Wait -PassThru -WindowStyle $window
if($Install){if($process.ExitCode -notin @(0,3010)){throw "Setup failed ($($process.ExitCode)); inspect $WorkDir"}}
elseif(-not(Select-String -LiteralPath "$WorkDir/setup.log" -SimpleMatch 'AURORA_CHECK_READY' -Quiet)){throw "Preflight blocked; inspect $WorkDir/setup.log"}
Write-Output "Completed. Logs: $WorkDir"
