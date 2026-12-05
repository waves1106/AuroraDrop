param([ValidateSet('Install','Uninstall','Restore','Tap')][string]$Role='Install',
      [string]$Target='', [switch]$AllowServiceSwitch, [switch]$Probe,
      [string]$ReportPath='', [string]$ExpectedTempRoot='', [string]$SetupTemp='',
      [string]$SetupPath='', [string]$SetupProcess64='', [switch]$CheckPayload, [switch]$AllowTapRepair)
$ErrorActionPreference='Stop'
if ($PSVersionTable.PSEdition -eq 'Desktop') {
  $env:PSModulePath = @((Join-Path $env:ProgramFiles 'WindowsPowerShell\Modules'),(Join-Path $PSHOME 'Modules')) -join ';'
}
try {
  . (Join-Path $PSScriptRoot 'native-tools.ps1')
  $result = Get-NativeToolPreflight -Role $Role -RequireAdmin -RequireNativeProcess
  if($Role -eq 'Install' -and $result.ExternalTap.RequiresConsent -and -not $AllowTapRepair){throw 'TAP_REPAIR_CONSENT_REQUIRED: shared TAP upgrade requires permission / 共享 TAP 升级需明确授权'}
  if ($CheckPayload) { Assert-InstallPayload $PSScriptRoot }
  if ($ExpectedTempRoot) {
    $root = [IO.Path]::GetFullPath($ExpectedTempRoot).TrimEnd('\') + '\'
    if (-not $SetupTemp.StartsWith($root,[StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetTempPath().TrimEnd('\') -ine $root.TrimEnd('\')) {
      throw "Actual temporary paths differ from requested root: expected=$root, Inno=$SetupTemp, PowerShell=$([IO.Path]::GetTempPath())"
    }
    $cursor=$root.TrimEnd('\')
    while($cursor){
      if((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Reparse point in setup TEMP refused'}
      $cursor=Split-Path $cursor -Parent
    }
    $acl=Get-Acl -LiteralPath $root
    if(-not $acl.AreAccessRulesProtected){throw 'Setup TEMP must have a protected administrator/SYSTEM ACL'}
    foreach($rule in $acl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])){
      if($rule.AccessControlType -eq 'Allow' -and $rule.IdentityReference.Value -notin @('S-1-5-18','S-1-5-32-544')){throw 'Setup TEMP grants access outside administrator/SYSTEM'}
    }
  }
  $targetError = ''
  if ($Target) {
    try { Assert-LifecycleTarget $Target -AllowServiceSwitch:$AllowServiceSwitch -Uninstall:($Role -eq 'Uninstall') }
    catch { $targetError = $_.Exception.Message; if (-not $Probe) { throw } }
  }
  $result | Add-Member NoteProperty SetupTemp $SetupTemp
  $result | Add-Member NoteProperty SetupPath $SetupPath
  $result | Add-Member NoteProperty SetupProcess64 $SetupProcess64
  $result | Add-Member NoteProperty Target $Target
  $result | Add-Member NoteProperty TargetBlockReason $targetError
  $result | Add-Member NoteProperty ProbeOnly ([bool]$Probe)
  $child = Get-CimInstance Win32_Process -Filter "ProcessId=$PID" -ErrorAction Stop
  $parent = Get-CimInstance Win32_Process -Filter "ProcessId=$($child.ParentProcessId)" -ErrorAction Stop
  $result | Add-Member NoteProperty ParentProcess ($parent | Select-Object ProcessId,ExecutablePath)
  if ($Probe) {
    $blockedMissingTool = $false
    try { [void](Resolve-NativeSystemTool 'aurora-deliberately-absent-preflight.exe') }
    catch { $blockedMissingTool = $_.Exception.Message -like 'Required native system tool missing:*' }
    if (-not $blockedMissingTool) { throw 'Missing-tool fail-closed test failed' }
    $result | Add-Member NoteProperty MissingToolBlocked $blockedMissingTool
  }
  $json = $result | ConvertTo-Json -Depth 5
  Write-Output $json
  if ($ReportPath) {
    $stream = [IO.File]::Open($ReportPath,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::Read)
    try { $bytes = [Text.UTF8Encoding]::new($true).GetBytes($json); $stream.Write($bytes,0,$bytes.Length) } finally { $stream.Dispose() }
  }
  exit 0
} catch { Write-Output ('PREFLIGHT FAILED: '+$_.Exception.Message); exit 1 }
