# Set up the dedicated TAP-Windows bridge for Concurrent mode.
param([switch]$Uninstall, [switch]$SelfTest, [switch]$PreflightOnly, [switch]$AllowSharedRepair,
      [string]$TransactionId=([guid]::NewGuid().ToString()), [string]$OnlyTransaction='')
$ErrorActionPreference = 'Stop'
$aliases = 'nekodrop', 'nekodrop-tap', 'nekodrop-tap-backup'
$creatable = 'nekodrop', 'nekodrop-tap'

# Match the radio's ComponentId check. A custom virtual NIC can have the same
# connection name, and other programs can own their own tap0901 interfaces.
function Get-TapGuids {
  $class = 'HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}'
  $root = Get-Item -LiteralPath $class
  try {
    foreach ($sub in $root.GetSubKeyNames() -match '^[0-9]{4}$') {
      # PnP can remove a numbered entry between enumeration and lookup.
      $key = $root.OpenSubKey($sub)
      if (-not $key) { continue }
      try {
        $id = [guid]::Empty
        if ($key.GetValue('ComponentId') -eq 'tap0901' -and
            [guid]::TryParse([string]$key.GetValue('NetCfgInstanceId'), [ref]$id)) { $id }
      } finally { $key.Dispose() }
    }
  } finally { $root.Dispose() }
}

function Test-Tap($adapter, $tapGuids) {
  $id = [guid]::Empty
  [guid]::TryParse([string]$adapter.InterfaceGuid, [ref]$id) -and $tapGuids -contains $id
}

function Select-Tap($adapters, $tapGuids) {
  foreach ($alias in $aliases) {
    foreach ($a in $adapters) {
      if ($a.Name -eq $alias -and $a.Status -ne 'Not Present' -and (Test-Tap $a $tapGuids)) { return $a }
    }
  }
}

function Get-TapSelection([bool]$upgrading) {
  for ($attempt = 0; ; $attempt++) {
    $known = @(Get-TapGuids)
    $adapters = @(Get-NetAdapter -IncludeHidden)
    $tap = Select-Tap $adapters $known
    # During upgrades, PnP can expose the old alias and the driver identity at
    # different times. Let the existing TAP settle before creating a fallback.
    $occupied = $adapters.Name | Where-Object { $_ -in $aliases } | Select-Object -First 1
    if ($tap -or $attempt -eq 10 -or (-not $upgrading -and -not $occupied)) {
      return [pscustomobject]@{ Adapter = $tap; Adapters = $adapters }
    }
    Start-Sleep -Milliseconds 500
  }
}

function New-TapName($adapters) {
  foreach ($alias in $creatable) {
    if ($adapters.Name -notcontains $alias) { return $alias }
  }
  throw "Cannot create a dedicated TAP: '$($creatable -join "' and '")' are occupied. No existing adapter was changed."
}

. (Join-Path $PSScriptRoot 'offline-tap.ps1')

if ($SelfTest) {
  function Adapter($name, $id, $status = 'Disconnected') {
    [pscustomobject]@{ Name = $name; InterfaceGuid = [guid]$id; Status = $status; PnPDeviceID = 'test' }
  }
  $vnic = Adapter 'nekodrop' '00000000-0000-0000-0000-000000000001'
  $backup = Adapter 'nekodrop-tap-backup' '00000000-0000-0000-0000-000000000002'
  $vpn = Adapter 'VPN' '00000000-0000-0000-0000-000000000003'
  $alt = Adapter 'nekodrop-tap' '00000000-0000-0000-0000-000000000004' 'Disabled'
  $canonical = Adapter 'nekodrop' '00000000-0000-0000-0000-000000000005'
  $supported = $vpn.InterfaceGuid, $backup.InterfaceGuid, $alt.InterfaceGuid, $canonical.InterfaceGuid
  if ((Select-Tap @($vnic,$vpn,$backup) $supported) -ne $backup) { throw 'did not select the existing backup TAP' }
  if ((Select-Tap @($backup,$vnic,$alt) $supported) -ne $alt) { throw 'did not prefer the dedicated alternate TAP' }
  if ((Select-Tap @($backup,$alt,$canonical) $supported) -ne $canonical) { throw 'did not prefer the canonical TAP' }
  $canonical.Status = 'Not Present'
  if ((Select-Tap @($canonical,$backup) $supported) -ne $backup) { throw 'selected a phantom' }
  if ((Select-Tap @($vnic,$vpn) $supported) -or (New-TapName @($vnic,$vpn)) -ne 'nekodrop-tap' -or
      (New-TapName @($vpn)) -ne 'nekodrop') { throw 'conflicting or unrelated adapter selected' }
  $blocked = $false
  try { New-TapName @($vnic,$alt) | Out-Null } catch { $blocked = $true }
  if (-not $blocked) { throw 'accepted two occupied creation names' }
  $all = @($vnic,$vpn,$backup,$alt,$canonical)
  $record=@{owner='AuroraDrop';created=$true;guid=[string]$alt.InterfaceGuid;pnpDeviceId=$alt.PnPDeviceID}
  $owned = @(Get-OwnedTapForRemoval $all $supported $record)
  if ($owned.Count -ne 1 -or $owned[0] -ne $alt) { throw 'wrong owned TAPs' }
  if (@(Get-OwnedTapForRemoval $all $supported $null).Count) { throw 'unproven legacy ownership accepted' }

  & {
    $canonical.Status = 'Disconnected'
    $probe = @{ DriverReady = $false }
    function Get-TapGuids { if ($probe.DriverReady) { $supported } }
    function Get-NetAdapter { param([switch]$IncludeHidden) $canonical }
    function Start-Sleep {
      param([int]$Milliseconds)
      if ($probe.DriverReady -or $Milliseconds -ne 500) { throw 'unexpected TAP retry' }
      $probe.DriverReady = $true
    }
    if ((Get-TapSelection $true).Adapter -ne $canonical -or -not $probe.DriverReady) {
      throw 'created a fallback before the existing TAP driver was enumerated'
    }
  }
  'dedicated TAP selection, upgrade retry and uninstall ownership self-test passed'
  return
}

try {
  . (Join-Path $PSScriptRoot 'native-tools.ps1')
  $native = Get-NativeToolPreflight -Role Tap -RequireNativeProcess:(!$PreflightOnly) -RequireAdmin:(!$PreflightOnly)
  if ($PreflightOnly) { $native | ConvertTo-Json -Depth 5; return }
} catch { throw ('PREFLIGHT FAILED: ' + $_.Exception.Message) }

if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole(
    [Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'TAP setup requires an administrator PowerShell.' }

$stateDir = Join-Path $env:ProgramData 'nekodrop'
$marker = Join-Path $stateDir 'auroradrop-tap-ownership.json'
if ($Uninstall) {
  $tapGuids = @(Get-TapGuids)
  $adapters = @(Get-NetAdapter -IncludeHidden)
  $ownership = if (Test-Path -LiteralPath $marker -PathType Leaf) { Get-Content -Raw -LiteralPath $marker | ConvertFrom-Json }
  if($OnlyTransaction -and $ownership.transaction -ne $OnlyTransaction){return}
  foreach ($a in @(Get-OwnedTapForRemoval $adapters $tapGuids $ownership)) {
    & $native.Tools['pnputil.exe'] /remove-device $a.PnPDeviceID | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "pnputil /remove-device exited $LASTEXITCODE" }
  }
  return
}

$before = @(Get-NetAdapter -IncludeHidden | ForEach-Object InterfaceGuid)
$dependency=Invoke-OfflineTapInstall -Source $PSScriptRoot -AllowSharedRepair:$AllowSharedRepair
$selection = Get-TapSelection ([bool](Get-Service -Name NekoDropService -ErrorAction SilentlyContinue))
$tap = $selection.Adapter
$adapters = $selection.Adapters
if (-not $tap) {
  $name = New-TapName $adapters
  function Find-NewTap {
    $known = @(Get-TapGuids)
    $new = @(Get-NetAdapter -IncludeHidden | Where-Object {
      $_.Status -ne 'Not Present' -and $_.PnPDeviceID -and $before -notcontains $_.InterfaceGuid -and (Test-Tap $_ $known)
    })
    if ($new.Count -gt 1) { throw 'Several new TAP adapters appeared; cannot identify the installer-created one.' }
    if ($new.Count) { $new[0] }
  }
  $tap=Find-NewTap # The fresh silent NSIS install can already create one.
  if (-not $tap) {
    # Upstream tapctl binds this instance only; unlike DevCon 'install' it
    # does not force-update every other VPN's matching tap0901 device.
    $create=Start-Process -FilePath $dependency.Tool -ArgumentList 'create --hwid tap0901' -WindowStyle Hidden -Wait -PassThru
    if ($create.ExitCode -ne 0) { throw "tapctl exited $($create.ExitCode)" }
    $deadline=(Get-Date).AddSeconds(30)
    do{$tap=Find-NewTap;if($tap){break};Start-Sleep -Milliseconds 500}while((Get-Date) -lt $deadline)
  }
  if (-not $tap) { throw 'no new TAP adapter appeared' }
  # Record before rename/configuration so cancellation/error rollback can
  # identify only this newly-created device, including the canonical alias.
  New-Item -ItemType Directory -Force $stateDir | Out-Null
  if(Test-Path -LiteralPath $marker){Copy-Item -LiteralPath $marker -Destination ($marker+'.'+[DateTime]::UtcNow.Ticks+'.bak')}
  @{owner='AuroraDrop';created=$true;guid=[string]([guid]$tap.InterfaceGuid);pnpDeviceId=$tap.PnPDeviceID;transaction=$TransactionId} |
    ConvertTo-Json | Set-Content -LiteralPath $marker -Encoding UTF8
  Rename-NetAdapter -InputObject $tap -NewName $name
  "created TAP adapter '$name' ($($tap.InterfaceDescription))"
} else {
  $name = $tap.Name
}

# Refresh the selected instance after rename/enable before configuring IPv4.
$id = [guid]$tap.InterfaceGuid
$deadline = (Get-Date).AddSeconds(30)
$enableRequested = $false
do {
  $tap = Get-NetAdapter -Name $name -IncludeHidden -ErrorAction SilentlyContinue |
         Where-Object { [guid]$_.InterfaceGuid -eq $id -and $_.Status -ne 'Not Present' } | Select-Object -First 1
  if ($tap -and $tap.Status -eq 'Disabled') {
    if (-not $enableRequested) { Enable-NetAdapter -InputObject $tap -Confirm:$false; $enableRequested = $true }
  } elseif ($tap -and $tap.ifIndex -gt 0 -and
            (Get-NetIPInterface -InterfaceIndex $tap.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue)) { break }
  if ((Get-Date) -gt $deadline) { throw "The selected TAP '$name' has no IPv4 interface after 30 s." }
  Start-Sleep -Milliseconds 500
} while ($true)
$index = $tap.ifIndex
Set-NetIPInterface -InterfaceIndex $index -AddressFamily IPv4 -Dhcp Enabled
Get-NetIPAddress -InterfaceIndex $index -AddressFamily IPv4 -PrefixOrigin Manual -ErrorAction SilentlyContinue |
  Remove-NetIPAddress -Confirm:$false -ErrorAction SilentlyContinue
Get-NetRoute -InterfaceIndex $index -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue |
  Where-Object Protocol -eq 'NetMgmt' | Remove-NetRoute -Confirm:$false -ErrorAction SilentlyContinue
Set-DnsClientServerAddress -InterfaceIndex $index -ResetServerAddresses
Set-NetIPInterface -InterfaceIndex $index -InterfaceMetric 500 -ErrorAction SilentlyContinue
Get-NetIPInterface -InterfaceIndex $index -AddressFamily IPv4 | Select-Object InterfaceAlias, Dhcp, ConnectionState
