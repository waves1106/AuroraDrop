# Shared by install, uninstall, TAP and offline recovery. Never searches PATH.
function Resolve-NativeSystemTool {
  param([Parameter(Mandatory=$true)][string]$Name,
        [string]$WindowsRoot = [Environment]::GetFolderPath('Windows'),
        [bool]$Is64BitOS = [Environment]::Is64BitOperatingSystem,
        [bool]$Is64BitProcess = [Environment]::Is64BitProcess)
  if ($Name -notmatch '^[a-zA-Z0-9.-]+\.exe$') { throw "Invalid system tool name: $Name" }
  $directory = if ($Is64BitOS -and -not $Is64BitProcess) { 'Sysnative' } else { 'System32' }
  $path = Join-Path (Join-Path $WindowsRoot $directory) $Name
  if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
    throw "Required native system tool missing: $path (process64=$Is64BitProcess, OS64=$Is64BitOS). No system changes made."
  }
  return $path
}

function Get-NativeToolPreflight {
  param([ValidateSet('Install','Uninstall','Restore','Tap')][string]$Role = 'Install',
        [switch]$RequireAdmin, [switch]$RequireNativeProcess)
  $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
  $admin = ([Security.Principal.WindowsPrincipal]$identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
  $tools = [ordered]@{}
  foreach ($name in @('pnputil.exe','netsh.exe','sc.exe','icacls.exe','fltmc.exe','WindowsPowerShell')) {
    if ($name -eq 'WindowsPowerShell') {
      $base = Split-Path (Resolve-NativeSystemTool 'sc.exe')
      $path = Join-Path $base 'WindowsPowerShell\v1.0\powershell.exe'
      if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Native PowerShell missing: $path" }
      $tools.powershell = $path
    } else { $tools[$name] = Resolve-NativeSystemTool $name }
  }
  if ($RequireAdmin -and -not $admin) { throw 'Preflight requires an elevated administrator token. No system changes made.' }
  if ($RequireNativeProcess -and -not [Environment]::Is64BitProcess) {
    throw "Run this script with native 64-bit PowerShell: $($tools.powershell). No system changes made."
  }
  $commands = @('Get-CimInstance','Get-PnpDevice','Get-NetAdapter','Stop-Service','Start-Service')
  if ($Role -eq 'Install') {
    $commands += @('New-SelfSignedCertificate','Export-Certificate','Import-Certificate','Set-AuthenticodeSignature',
      'Get-AuthenticodeSignature','Get-AppxPackage','Remove-AppxPackage','Get-NetFirewallRule','Remove-NetFirewallRule','New-NetFirewallRule','New-Service')
  } elseif ($Role -eq 'Uninstall') {
    $commands += @('Get-NetFirewallRule','Remove-NetFirewallRule','Get-AppxPackage','Remove-AppxPackage')
  } elseif ($Role -eq 'Restore') {
    $commands += @('Set-Service','Enable-NetAdapter','Disable-NetAdapter','Get-PnpDeviceProperty')
  }
  if ($Role -in @('Install','Tap','Uninstall')) {
    $commands += @('Rename-NetAdapter','Enable-NetAdapter','Get-NetIPInterface','Set-NetIPInterface',
      'Get-NetIPAddress','Remove-NetIPAddress','Get-NetRoute','Remove-NetRoute','Set-DnsClientServerAddress')
  }
  foreach ($command in $commands) { [void](Get-Command $command -CommandType Cmdlet,Function -ErrorAction Stop) }
  if ($Role -in @('Install','Uninstall')) { [void](Get-PSDrive Cert -ErrorAction Stop) }
  $external = if($Role -eq 'Install'){Assert-TapPrerequisite}else{$null}
  [pscustomobject]@{
    PowerShellPath = (Get-Process -Id $PID).Path
    Process64 = [Environment]::Is64BitProcess
    OS64 = [Environment]::Is64BitOperatingSystem
    User = $identity.Name; SID = $identity.User.Value; Elevated = $admin
    Role = $Role; Tools = $tools; Temp = [IO.Path]::GetTempPath(); ExternalTap = $external
  }
}

function Assert-LifecycleTarget {
  param([string]$Target, [switch]$AllowServiceSwitch, [switch]$Uninstall, [switch]$AllowInnoBootstrap)
  $full = [IO.Path]::GetFullPath($Target).TrimEnd('\')
  if ($full.Length -le 3) { throw 'Refusing a drive-root installation target.' }
  $cursor = $full
  while ($cursor) {
    if ((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
      throw "Refusing reparse point in target: $cursor"
    }
    $cursor = Split-Path $cursor -Parent
  }
  $service = Get-CimInstance Win32_Service -Filter "Name='NekoDropService'" -ErrorAction Stop
  . (Join-Path $PSScriptRoot 'migration-journal.ps1')
  $owner=Get-LifecycleServiceOwner $service
  $expected = Join-Path $full 'NekoDropService.exe'
  $sameService = $service -and ($owner.Executable -ieq $expected)
  if ($service -and -not $sameService -and ($Uninstall -or -not $AllowServiceSwitch)) {
    throw "Shared NekoDropService belongs to $($service.PathName). Refusing shared service/certificate/driver/Shell changes."
  }
  $marker = Join-Path $full 'auroradrop-install-complete.json'
  if (Test-Path -LiteralPath $full) {
    $contents = @(Get-ChildItem -LiteralPath $full -Force -ErrorAction Stop)
    # Setup creates its own uninstall bookkeeping AFTER PrepareToInstall.
    # Only the post-install script may accept those files in an otherwise empty
    # target. The early preflight never accepts even this bootstrap residue.
    if ($AllowInnoBootstrap -and $contents.Count -gt 0 -and
        @($contents | Where-Object {$_.PSIsContainer -or $_.Name -notmatch '^unins\d{3}\.(exe|dat|msg)$'}).Count -eq 0) { return }
    if ($contents.Count -gt 0) {
      if (-not (Test-Path -LiteralPath $marker -PathType Leaf)) {
        throw "Incomplete or unrecognized installation: $full. Preserve the entire RC.1 directory; do not launch its client or uninstaller. Move it aside manually only after backup and approval."
      }
      $state = Get-Content -LiteralPath $marker -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
      if ($state.status -ne 'complete' -or $state.target -ine $full -or -not $sameService) {
        throw "Installation completion record and shared service do not agree: $full"
      }
    }
  }
}

function Assert-TapPrerequisite {
  param([string]$Root='')
  if(-not $Root){
    $programFiles=if([Environment]::Is64BitOperatingSystem -and $env:ProgramW6432){$env:ProgramW6432}else{$env:ProgramFiles}
    $Root=Join-Path $programFiles 'TAP-Windows'
  }
  $tool=Join-Path $Root 'bin/tapinstall.exe';$inf=Join-Path $Root 'driver/OemVista.inf'
  if(-not(Test-Path -LiteralPath $tool -PathType Leaf) -or -not(Test-Path -LiteralPath $inf -PathType Leaf)) {
    throw '缺少官方 TAP-Windows + Utilities；请从官网安装后点击重试。 / Official TAP-Windows with Utilities is required for concurrent Wi-Fi. Install it separately from https://build.openvpn.net/downloads/releases/ into the default TAP-Windows directory, then rerun AuroraDrop Setup. No system changes performed.'
  }
  $signature=Get-AuthenticodeSignature -LiteralPath $tool -ErrorAction Stop
  if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(OpenVPN|Microsoft)'){throw 'Installed TAP utility signature is not valid: install official TAP-Windows with Utilities separately.'}
  if((Get-Content -LiteralPath $inf -Raw -ErrorAction Stop) -notmatch '(?im)^\s*%Provider%\s*=\s*tap0901'){throw 'Installed TAP INF is not the expected tap0901 driver.'}
  [pscustomobject]@{Tool=$tool;Inf=$inf;ExternalDependency=$true}
}

function Assert-InstallPayload([string]$Source) {
  foreach ($name in @('nekodrop.exe','NekoDropService.exe','uninstall.ps1','restore.ps1','restore.cmd',
      'native-tools.ps1','migration-journal.ps1','preflight.ps1','setup-tap.ps1','AuroraSigning.dll','native-signing.ps1','AuroraJpeg2000.dll',
      'shell/nekodrop-shell.msix','driver/winawdl_regproxy.inf','driver/winawdl_regproxy.cat','driver/winawdl_regproxy.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $Source $name) -PathType Leaf)) { throw "Required installer payload missing: $Source\$name" }
  }
  $tap=Assert-TapPrerequisite
  Write-Output ("TAP_PREFLIGHT: external tool={0}; INF={1}" -f $tap.Tool,$tap.Inf)
  . (Join-Path $Source 'native-signing.ps1')
  $signing = Initialize-AuroraSigning $Source
  Assert-AuroraCatalog (Join-Path $Source 'driver/winawdl_regproxy.cat') @((Join-Path $Source 'driver/winawdl_regproxy.dll'),(Join-Path $Source 'driver/winawdl_regproxy.inf'))
  Write-Output ("SIGNING_PREFLIGHT: helper={0}; system={1}; process64={2}; SDKToolsUsed=False" -f $signing.Helper,$signing.SystemSigner,$signing.Process64)
}
