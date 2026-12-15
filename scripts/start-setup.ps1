# Safe default: diagnostic only. Actual installation requires the explicit -Install switch.
# UAC happens BEFORE temp environment creation; Setup never elevates a second time.
param([Parameter(Mandatory=$true)][string]$Setup,
      [Parameter(Mandatory=$true)][string]$WorkDir,
      [string]$TempRoot='',
      [string]$Target="$env:ProgramFiles\AuroraDrop",
      [switch]$Install,[switch]$AllowServiceSwitch,[switch]$Elevated)
throw 'System deployment is unavailable in the AuroraDrop 1.1.0 source release.'
$ErrorActionPreference='Stop'
$repo=Split-Path $PSScriptRoot -Parent
. "$repo/installer/native-tools.ps1"
$Setup=[IO.Path]::GetFullPath($Setup);$WorkDir=[IO.Path]::GetFullPath($WorkDir)
if(-not(Test-Path -LiteralPath $Setup -PathType Leaf)){throw "Setup not found: $Setup"}
$admin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if(-not $Elevated) {
  if(Test-Path -LiteralPath "$WorkDir/before-elevation.json"){throw "Use a fresh launcher work directory: $WorkDir"}
  [void][IO.Directory]::CreateDirectory($WorkDir)
  @{user=[Security.Principal.WindowsIdentity]::GetCurrent().Name;elevated=$admin;process64=[Environment]::Is64BitProcess;temp=[IO.Path]::GetTempPath();setup=$Setup;target=$Target;install=[bool]$Install} | ConvertTo-Json | Set-Content -LiteralPath "$WorkDir/before-elevation.json" -Encoding UTF8
  # EncodedCommand preserves spaces, #, Unicode and literal single quotes through UAC.
  function Quote-PS([string]$text){return "'"+$text.Replace("'","''")+"'"}
  $command='& '+(Quote-PS $PSCommandPath)+' -Setup '+(Quote-PS $Setup)+' -WorkDir '+(Quote-PS $WorkDir)+' -Target '+(Quote-PS $Target)+' -Elevated'
  if($TempRoot){$command+=' -TempRoot '+(Quote-PS $TempRoot)}
  if($Install){$command+=' -Install'};if($AllowServiceSwitch){$command+=' -AllowServiceSwitch'}
  $encoded=[Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
  $start=@{FilePath=(Get-NativeToolPreflight).Tools.powershell;ArgumentList="-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand $encoded";WindowStyle='Hidden';PassThru=$true;Wait=$true}
  if(-not $admin){$start.Verb='RunAs'}
  $process=Start-Process @start
  if($process.ExitCode){throw "Elevated launcher failed: $($process.ExitCode). Inspect $WorkDir"}
  return
}
try {
  if(-not $admin){throw 'Elevated launcher has no administrative token'}
  if($PSVersionTable.PSEdition -eq 'Desktop'){$env:PSModulePath=@((Join-Path $env:ProgramFiles 'WindowsPowerShell/Modules'),(Join-Path $PSHOME 'Modules')) -join ';'}
  $native=Get-NativeToolPreflight -RequireAdmin -RequireNativeProcess
  $temp=if($TempRoot){[IO.Path]::GetFullPath($TempRoot)}else{Join-Path $WorkDir 'probe-temp'}
  if((Test-Path -LiteralPath $temp) -and @(Get-ChildItem -LiteralPath $temp -Force).Count){throw "Preserving nonempty temp root: $temp"}
  if((Test-Path -LiteralPath $temp) -and ((Get-Item -LiteralPath $temp -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Reparse temp root: $temp"}
  # Reject reparse ancestors; protect the new local root before execution.
  foreach($ancestorRoot in @($WorkDir,(Split-Path $temp -Parent))) {
    $cursor=$ancestorRoot
    while($cursor){if((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw "Reparse point: $cursor"};$cursor=Split-Path $cursor -Parent}
  }
  if($temp -notmatch '^[A-Za-z]:\\'){throw 'A local absolute temporary directory is required'}
  [void][IO.Directory]::CreateDirectory($temp)
  & $native.Tools['icacls.exe'] $temp /inheritance:r /grant:r '*S-1-5-18:(OI)(CI)F' '*S-1-5-32-544:(OI)(CI)F' | Out-File -LiteralPath "$WorkDir/temp-acl.txt" -Encoding UTF8
  if($LASTEXITCODE){throw 'Failed to protect temporary root'}
  $env:TEMP=$temp;$env:TMP=$temp
  if([IO.Path]::GetTempPath().TrimEnd('\') -ine $temp){throw 'Elevated process temp mismatch'}
  if(-not $Install){& "$PSScriptRoot/audit-installation.ps1" -Target $Target -ReportPath "$WorkDir/audit-before.json"}
  $arguments=@('/SP-','/NORESTART','/NOCLOSEAPPLICATIONS','/NOFORCECLOSEAPPLICATIONS','/NORESTARTAPPLICATIONS',('/DIR="'+$Target+'"'),('/AURORATEMPROOT="'+$temp+'"'),('/LOG="'+$WorkDir+'\setup.log"'))
  if($AllowServiceSwitch){$arguments+='/ALLOWNEKODROPSWITCH'}
  if(-not $Install){$arguments+=@('/VERYSILENT','/SUPPRESSMSGBOXES','/AURORAPROBE',('/AURORAPROBEREPORT="'+$WorkDir+'\probe.json"'))}
  @{native=$native;arguments=$arguments;tempRoot=$temp;target=$Target;install=[bool]$Install;setupSHA256=(Get-FileHash -LiteralPath $Setup).Hash} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$WorkDir/after-elevation.json" -Encoding UTF8
  $process=Start-Process -FilePath $Setup -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
  @{setupExitCode=$process.ExitCode;probeOnly=(!$Install)} | ConvertTo-Json | Set-Content -LiteralPath "$WorkDir/result.json" -Encoding UTF8
  if(-not $Install) {
    & "$PSScriptRoot/audit-installation.ps1" -Target $Target -ReportPath "$WorkDir/audit-after.json"
    if(-not(Test-Path -LiteralPath "$WorkDir/probe.json")){throw 'Setup did not produce its diagnostic report'}
    $probe=Get-Content -LiteralPath "$WorkDir/probe.json" -Raw | ConvertFrom-Json
    if(-not $probe.Process64 -or -not $probe.Elevated -or $probe.SetupProcess64 -ne '1'){throw 'Unexpected actual Setup/PowerShell architecture or token'}
    if(-not(Select-String -LiteralPath "$WorkDir/setup.log" -SimpleMatch 'AURORA_PROBE_PASSED' -Quiet)){throw 'Setup probe did not reach its safe exit'}
    # Run the SAME production preflight, with the service-switch flag, so the
    # incomplete RC.1 target must block before any installation initialization.
    $checkArgs=@($arguments | Where-Object {$_ -ne '/AURORAPROBE' -and $_ -notlike '/AURORAPROBEREPORT=*' -and $_ -notlike '/LOG=*'})
    $checkArgs+=@('/AURORACHECKONLY',('/LOG="'+$WorkDir+'\check-only.log"'))
    if($checkArgs -notcontains '/ALLOWNEKODROPSWITCH'){$checkArgs+='/ALLOWNEKODROPSWITCH'}
    $check=Start-Process -FilePath $Setup -ArgumentList $checkArgs -PassThru -Wait -WindowStyle Hidden
    if(-not(Select-String -LiteralPath "$WorkDir/check-only.log" -SimpleMatch 'AURORA_CHECK_BLOCKED: PREFLIGHT FAILED: Incomplete or unrecognized installation:' -Quiet)){
      throw 'Current RC.1 residue was not rejected by the production preflight'
    }
    $wrongArgs=@($arguments | Where-Object {$_ -notlike '/AURORAPROBEREPORT=*' -and $_ -notlike '/AURORATEMPROOT=*' -and $_ -notlike '/LOG=*'})
    $wrongArgs+=@(('/AURORATEMPROOT="'+$temp+'\deliberately-wrong-root"'),('/LOG="'+$WorkDir+'\wrong-temp.log"'))
    $wrong=Start-Process -FilePath $Setup -ArgumentList $wrongArgs -PassThru -Wait -WindowStyle Hidden
    if(-not(Select-String -LiteralPath "$WorkDir/wrong-temp.log" -SimpleMatch 'Temporary root mismatch:' -Quiet)){throw 'Incorrect requested temp root was not rejected'}
    # InitializeSetup=False intentionally returns Inno initialization exit code 1.
  } elseif($process.ExitCode -notin @(0,3010)){throw "Setup failed: $($process.ExitCode)"}
  'Validated '+(Get-Date -Format o) | Set-Content -LiteralPath "$WorkDir/complete.txt" -Encoding UTF8
} catch {$_ | Out-String | Set-Content -LiteralPath "$WorkDir/launcher-error.txt" -Encoding UTF8;exit 1}
