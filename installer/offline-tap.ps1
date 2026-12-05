# SPDX-License-Identifier: GPL-2.0-only
# No URLs, downloads, global TAP uninstall or wildcard adapter removal here.
function Get-TapDriverInventory {
  $class='HKLM:\SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}'
  $registry=Get-Item -LiteralPath $class -ErrorAction Stop
  $drivers=@(try{
    foreach($name in $registry.GetSubKeyNames() -match '^\d{4}$'){
      $key=$registry.OpenSubKey($name);if(-not $key){continue}
      try{
        if($key.GetValue('ComponentId') -eq 'tap0901'){
          $v=$null;try{$v=[version]$key.GetValue('DriverVersion')}catch{}
          [pscustomobject]@{Version=$v;Guid=[string]$key.GetValue('NetCfgInstanceId');Inf=[string]$key.GetValue('InfPath');Description=[string]$key.GetValue('DriverDesc')}
        }
      }finally{$key.Dispose()}
    }
  }finally{$registry.Dispose()})
  $programFiles=if($env:ProgramW6432){$env:ProgramW6432}else{$env:ProgramFiles}
  $root=Join-Path $programFiles 'TAP-Windows'
  $inf=Join-Path $root 'driver/OemVista.inf'
  $packageVersion=$null
  if(Test-Path -LiteralPath $inf -PathType Leaf){
    $content=Get-Content -LiteralPath $inf -Raw
    if($content -match '(?im)^\s*DriverVer\s*=\s*[^,]+,\s*([\d.]+)'){$packageVersion=[version]$Matches[1]}
    elseif($content -match '(?im)^\s*DriverVer\s*='){throw 'Cannot identify existing TAP driver version; no automatic replacement / 无法识别现有驱动版本'}
  }
  $damaged=$false;$systemVersion=$null
  if($drivers.Count){
    $sys=Join-Path $env:windir 'System32/drivers/tap0901.sys'
    if(-not(Test-Path -LiteralPath $sys -PathType Leaf)){$damaged=$true}
    else{
      $signature=Get-AuthenticodeSignature -LiteralPath $sys;$damaged=$signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(Microsoft|OpenVPN)'
      $info=[Diagnostics.FileVersionInfo]::GetVersionInfo($sys)
      if($info.FileMajorPart -gt 0){$systemVersion=[version]('{0}.{1}.{2}.{3}' -f $info.FileMajorPart,$info.FileMinorPart,$info.FileBuildPart,$info.FilePrivatePart)}
      else{throw 'Cannot identify installed TAP SYS version; refusing automatic replacement'}
    }
  }
  [pscustomobject]@{Drivers=$drivers;PackageVersion=$packageVersion;SystemVersion=$systemVersion;Root=$root;Damaged=$damaged;UtilitiesPresent=(Test-Path -LiteralPath (Join-Path $root 'bin/tapinstall.exe') -PathType Leaf)}
}

function Get-OfflineTapPlan {
  param([Parameter(Mandatory)]$Inventory,[version]$BundleVersion=[version]'9.27.0.0')
  $versions=@($Inventory.Drivers | ForEach-Object {$_.Version})
  if(@($Inventory.Drivers|Where-Object {$null -eq $_.Version}).Count){throw 'Unknown shared TAP driver version; automatic changes refused / 现有 TAP 版本未知'}
  if($Inventory.PackageVersion){$versions+= $Inventory.PackageVersion}
  if($Inventory.SystemVersion){$versions+= $Inventory.SystemVersion}
  $highest=$versions|Sort-Object -Descending|Select-Object -First 1
  $unsafe=@($versions|Where-Object {$_ -lt [version]'9.27.0.0'}).Count -gt 0
  # Updating the shared stack can affect other VPNs. Never downgrade a newer
  # instance even with upgrade consent; a mixed stack needs manual diagnosis.
  if($unsafe -and $highest -gt $BundleVersion){throw 'Mixed old/new TAP stack: cannot repair without risking downgrade / 混合版本需单独诊断'}
  if($Inventory.Damaged -and $highest -gt $BundleVersion){throw 'Newer TAP is damaged: bundled version cannot safely downgrade it / 较新 TAP 损坏，拒绝降级'}
  [pscustomobject]@{Action=$(if(-not $highest){'Install'}elseif($unsafe){'UpgradeWithConsent'}elseif($Inventory.Damaged){'RepairWithConsent'}else{'Reuse'});
    RequiresConsent=($unsafe -or $Inventory.Damaged);HighestVersion=[string]$highest;BundleVersion=[string]$BundleVersion;
    Utilities=$(if($Inventory.UtilitiesPresent){'Existing'}else{'BundledPrivate'});Inventory=$Inventory}
}

function Assert-OfflineTapBundle {
  param([string]$Source=$PSScriptRoot)
  $root=Join-Path $Source 'tap';$manifest=Join-Path $root 'bundle.json'
  if(-not(Test-Path -LiteralPath $manifest -PathType Leaf)){throw 'Offline TAP payload missing / 离线 TAP 依赖包缺失'}
  $bundle=Get-Content -LiteralPath $manifest -Raw|ConvertFrom-Json
  if([version]$bundle.version -lt [version]'9.27.0.0'){throw 'Unsafe TAP version in bundle'}
  foreach($item in $bundle.files){
    if($item.path -notmatch '^[a-zA-Z0-9._/-]+$' -or $item.path.Contains('..')){throw 'Invalid TAP manifest path'}
    $file=Join-Path $root $item.path
    if(-not(Test-Path -LiteralPath $file -PathType Leaf) -or (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ine $item.sha256){throw "TAP payload integrity failed: $($item.path)"}
  }
  foreach($required in @('tap-windows.exe','tapctl.exe','tapinstall.exe','driver/OemVista.inf','driver/tap0901.sys','driver/tap0901.cat')){
    if(@($bundle.files|Where-Object path -eq $required).Count -ne 1){throw "TAP manifest missing $required"}
  }
  foreach($name in @('driver/tap0901.sys','driver/tap0901.cat')){
    $s=Get-AuthenticodeSignature -LiteralPath (Join-Path $root $name)
    if($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch 'Microsoft'){throw "Invalid official TAP driver signature: $name"}
  }
  # Verify the INF/SYS membership in the signed vendor catalog; hashes alone
  # do not establish vendor authenticity. No SDK signer is redistributed.
  . (Join-Path $Source 'native-signing.ps1')
  [void](Initialize-AuroraSigning $Source)
  Assert-AuroraCatalog (Join-Path $root 'driver/tap0901.cat') @((Join-Path $root 'driver/OemVista.inf'),(Join-Path $root 'driver/tap0901.sys'))
  [pscustomobject]@{Root=$root;Version=[version]$bundle.version;Manifest=$bundle;Tool=(Join-Path $root 'tapctl.exe')}
}

function Invoke-OfflineTapInstall {
  param([string]$Source=$PSScriptRoot,[switch]$AllowSharedRepair)
  $bundle=Assert-OfflineTapBundle $Source
  $plan=Get-OfflineTapPlan (Get-TapDriverInventory) $bundle.Version
  if($plan.RequiresConsent -and -not $AllowSharedRepair){throw 'Existing shared TAP needs upgrade consent; no driver was changed / 共享 TAP 升级需要明确授权'}
  if($plan.Action -ne 'Reuse'){
    $exe=Join-Path $bundle.Root 'tap-windows.exe'
    $process=Start-Process -FilePath $exe -ArgumentList '/S /SELECT_UTILITIES=1' -Wait -PassThru -WindowStyle Hidden
    if($process.ExitCode -notin @(0,3010)){throw "Offline TAP installer failed ($($process.ExitCode)) / 离线依赖安装失败"}
    # Do not claim success merely because NSIS returned zero.
    $after=Get-OfflineTapPlan (Get-TapDriverInventory) $bundle.Version
    if($after.Action -ne 'Reuse'){throw 'Offline TAP install did not produce a compatible dependency / 安装后重新检测未通过'}
    if($process.ExitCode -eq 3010){throw 'TAP requires a restart; installation paused safely. Restart before retrying / TAP 需要重启后重试'}
  }
  # Private source-built tools cover absent/broken global Utilities without
  # touching newer driver packages or another VPN installation's files.
  $bundle
}

function Get-OwnedTapForRemoval {
  param($Adapters,$TapGuids,$Ownership)
  if(-not $Ownership -or $Ownership.owner -ne 'AuroraDrop' -or -not $Ownership.created){return}
  foreach($a in $Adapters){
    if([string]([guid]$a.InterfaceGuid) -eq $Ownership.guid -and $a.PnPDeviceID -eq $Ownership.pnpDeviceId -and
       $TapGuids -contains [guid]$a.InterfaceGuid){$a}
  }
}
