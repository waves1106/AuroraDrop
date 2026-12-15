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
  $external = $null
  if($Role -eq 'Install'){
    . (Join-Path $PSScriptRoot 'offline-tap.ps1')
    $external=Get-OfflineTapPlan (Get-TapDriverInventory)
  }
  [pscustomobject]@{
    PowerShellPath = (Get-Process -Id $PID).Path
    Process64 = [Environment]::Is64BitProcess
    OS64 = [Environment]::Is64BitOperatingSystem
    User = $identity.Name; SID = $identity.User.Value; Elevated = $admin
    Role = $Role; Tools = $tools; Temp = [IO.Path]::GetTempPath(); ExternalTap = $external
  }
}

# Only accept known application host + managed service pairs. File metadata alone is insufficient.
function Assert-AuroraServicePair([string]$Directory) {
 $root=[IO.Path]::GetFullPath($Directory).TrimEnd('\')
 $cursor=$root
 while($cursor){
  if((Get-Item -LiteralPath $cursor -Force -ErrorAction Stop).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unsafe service ancestor'}
  $cursor=Split-Path $cursor -Parent
 }
 $hashes=foreach($name in 'NekoDropService.exe','NekoDropService.dll'){
  $path=Join-Path $root $name
  if((Get-Item -LiteralPath $path -Force -ErrorAction Stop).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unsafe service link'}
  (Get-FileHash -LiteralPath $path -Algorithm SHA256 -ErrorAction Stop).Hash
 }
 $known=@(
  '64d342baafb5067672088cf141ba47e9ae5e6e6a1b034ee1ec795d39f1c218b6:b3173d866ef8a0ba0ba8d8f62b9bbc39da16ffe23007c18f0f863469ca2cff0f',
  '109780a867529e6244643c5236951590795dfdc6f7359e5d8a5a592d5989ce14:2d07e9b74276d5552943690b73ee94cb72145ad33d01c84f558abba9bd5f7a8a',
  '109780a867529e6244643c5236951590795dfdc6f7359e5d8a5a592d5989ce14:9f0df8334a4d60181b29695f80c7fd86279483bacc06442de397c9e3eb8b0d2d'
 )
 if(($hashes -join ':') -notin $known){throw 'Unrecognized service build. Preserve the installation for manual review.'}
}
function Get-AuroraMarker([string]$Directory){
 $path=Join-Path $Directory 'auroradrop-install-complete.json'
 if(!(Test-Path -LiteralPath $path -PathType Leaf)){throw 'Incomplete or unrecognized installation. Keep this directory and select a separate empty location.'}
 $file=Get-Item -LiteralPath $path -Force -ErrorAction Stop
 if(($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $file.Length -gt 16384){throw 'Unsafe installation marker'}
 $state=Get-Content -LiteralPath $path -Raw -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
 if($state.target -isnot [string] -or $state.target -ine $Directory -or $state.status -isnot [string] -or $state.status -ne 'complete' -or $state.version -isnot [string] -or $state.version -notin @('1.0.2','1.1.0')){throw 'Incomplete or mismatched installation record. Preserve the old directory and journal for review.'}
 $state
}
function Assert-AuroraProtectedRoot([string]$Directory){
 $acl=Get-Acl -LiteralPath $Directory -ErrorAction Stop
 $descriptor=[Security.AccessControl.RawSecurityDescriptor]::new($acl.GetSecurityDescriptorBinaryForm(),0)
 if($null -eq $descriptor.DiscretionaryAcl){throw 'Unsafe write permissions: null DACL'}
 $trusted=@('S-1-5-18','S-1-5-32-544','S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464')
 if($acl.GetOwner([Security.Principal.SecurityIdentifier]).Value -notin $trusted){throw 'Service directory has an unverified owner'}
 foreach($ace in $acl.GetAccessRules($true,$true,[Security.Principal.SecurityIdentifier])){
  if($ace.IdentityReference.Value -eq 'S-1-3-0' -and ($ace.PropagationFlags -band [Security.AccessControl.PropagationFlags]::InheritOnly)){continue}
  if($ace.AccessControlType -eq 'Allow' -and $ace.IdentityReference.Value -notin $trusted -and ([int]$ace.FileSystemRights -band 0x500D0156)){throw 'Unsafe write permissions. Preserve the old installation for administrator review. Choose a protected folder under Program Files.'}
 }
}

# Check the complete service load path, including managed and native dependencies.
function Assert-AuroraServiceTree([string]$Directory) {
 $pending=New-Object 'System.Collections.Generic.Stack[string]'
 $pending.Push($Directory)
 while($pending.Count) {
  $path=$pending.Pop()
  $item=Get-Item -LiteralPath $path -Force -ErrorAction Stop
  if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unsafe link inside service tree'}
  Assert-AuroraProtectedRoot $path
  if($item.PSIsContainer){
   foreach($child in Get-ChildItem -LiteralPath $path -Force -ErrorAction Stop){$pending.Push($child.FullName)}
  }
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
  if($full -notmatch '^[A-Za-z]:\\' -or $full.Substring(2).Contains(':') -or $full -match '[. ](\\|$)'){throw 'Use a canonical local installation path'}
  $parent=Split-Path $full -Parent
  while($parent -and $parent.Length -gt 3){
    Assert-AuroraProtectedRoot $parent
    $parent=Split-Path $parent -Parent
  }
  if((Split-Path $full -Parent).Length -le 3){throw 'Use a protected parent directory'}
  if(Test-Path -LiteralPath $full){
    # Inno creates the directory immediately before the post-install stage.
    Assert-AuroraProtectedRoot $full
  } elseif($Uninstall){throw 'No installed target'}
  $service = Get-CimInstance Win32_Service -Filter "Name='NekoDropService'" -ErrorAction Stop
  . (Join-Path $PSScriptRoot 'migration-journal.ps1')
  $owner=Get-LifecycleServiceOwner $service
  $expected = Join-Path $full 'NekoDropService.exe'
  $sameService = $service -and ($owner.Executable -ieq $expected)
  if ($service) {
    if($owner.Executable -ine (Join-Path $owner.Root 'NekoDropService.exe')){throw 'Unexpected service name'}
    Assert-AuroraProtectedRoot (Split-Path $owner.Root -Parent)
    Assert-AuroraServiceTree $owner.Root
    foreach($item in 'NekoDropService.exe','NekoDropService.dll','auroradrop-install-complete.json'){
      Assert-AuroraProtectedRoot (Join-Path $owner.Root $item)
    }
    Assert-AuroraServicePair $owner.Root
    $null=Get-AuroraMarker $owner.Root
    if(!$sameService -and (($full+'\').StartsWith($owner.Root+'\',[StringComparison]::OrdinalIgnoreCase) -or ($owner.Root+'\').StartsWith($full+'\',[StringComparison]::OrdinalIgnoreCase))){throw 'Nested installation directories are unsafe'}
  }
  if ($service -and -not $sameService -and ($Uninstall -or -not $AllowServiceSwitch)) {
    throw "Shared NekoDropService belongs to $($service.PathName). Refusing shared service/certificate/driver/Shell changes."
  }
  if($Uninstall -and !$sameService){throw "Cannot uninstall without the owned service"}
  if (Test-Path -LiteralPath $full) {
    $contents = @(Get-ChildItem -LiteralPath $full -Force -ErrorAction Stop)
    # Setup creates its own uninstall bookkeeping AFTER PrepareToInstall.
    # Only the post-install script may accept those files in an otherwise empty
    # target. The early preflight never accepts even this bootstrap residue.
    if ($AllowInnoBootstrap -and $contents.Count -gt 0 -and
        @($contents | Where-Object {$_.PSIsContainer -or $_.Name -notmatch '^unins\d{3}\.(exe|dat|msg)$'}).Count -eq 0) { return }
    if($Uninstall -and !$contents.Count){throw "Uninstall requires a completed installation"}
    if ($contents.Count -gt 0) {
      $state=Get-AuroraMarker $full
      Assert-AuroraServicePair $full
      Assert-AuroraProtectedRoot $full
      if(!$Uninstall -and (!$sameService -or (Test-Path -LiteralPath (Join-Path $full 'appleid')))){
        throw "AURORA_NEW_DIRECTORY_REQUIRED: Preserve $full. Choose a separate empty folder. Confirm migration separately if prompted."
      }
      if(!$sameService){throw 'Installation completion record and shared service do not agree. Uninstall refused.'}
      Assert-AuroraServiceTree $full
    }
  }
}

function Assert-TapPrerequisite {
  param([string]$Root=$PSScriptRoot)
  . (Join-Path $PSScriptRoot 'offline-tap.ps1')
  Assert-OfflineTapBundle $Root
}

function Assert-InstallPayload([string]$Source) {
  foreach ($name in @('nekodrop.exe','NekoDropService.exe','uninstall.ps1','restore.ps1','restore.cmd',
      'native-tools.ps1','offline-tap.ps1','migration-journal.ps1','preflight.ps1','setup-tap.ps1','AuroraSigning.dll','native-signing.ps1','AuroraJpeg2000.dll',
      'shell/nekodrop-shell.msix','driver/winawdl_regproxy.inf','driver/winawdl_regproxy.cat','driver/winawdl_regproxy.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $Source $name) -PathType Leaf)) { throw "Required installer payload missing: $Source\$name" }
  }
  $tap=Assert-TapPrerequisite $Source
  Write-Output ("TAP_PREFLIGHT: bundled version={0}; private tool={1}; runtime downloads=False" -f $tap.Version,$tap.Tool)
  . (Join-Path $Source 'native-signing.ps1')
  $signing = Initialize-AuroraSigning $Source
  Assert-AuroraCatalog (Join-Path $Source 'driver/winawdl_regproxy.cat') @((Join-Path $Source 'driver/winawdl_regproxy.dll'),(Join-Path $Source 'driver/winawdl_regproxy.inf'))
  Write-Output ("SIGNING_PREFLIGHT: helper={0}; system={1}; process64={2}; SDKToolsUsed=False" -f $signing.Helper,$signing.SystemSigner,$signing.Process64)
}
