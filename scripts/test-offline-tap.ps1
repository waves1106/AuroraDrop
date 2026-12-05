# SPDX-License-Identifier: GPL-2.0-only
# Decision/ownership/installer protocol tests with injected OS mutations.
# These are NOT clean-Windows installation or wireless acceptance results.
param([Parameter(Mandatory)][string]$OutFile)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutFile){throw 'Preserve existing results'}
. "$PSScriptRoot/../installer/offline-tap.ps1"
$checks=New-Object Collections.Generic.List[object]
function Check([string]$Name,[scriptblock]$Test){& $Test;$checks.Add(@{name=$Name;status='Passed';scope='mocked OS mutations / actual PowerShell decision and ownership code'})}
function Assert($value,[string]$why){if(-not $value){throw $why}}
function Inventory($versions=@(),[bool]$utilities=$false,[bool]$damaged=$false){
 @{Drivers=@($versions|ForEach-Object {@{Version=$(if($_){[version]$_}else{$null})}});PackageVersion=$null;Root='C:\TAP';UtilitiesPresent=$utilities;Damaged=$damaged}
}
Check 'fresh install selected' {Assert ((Get-OfflineTapPlan (Inventory)).Action -eq 'Install') 'not fresh install'}
Check 'healthy dependency reused' {Assert ((Get-OfflineTapPlan (Inventory @('9.27.0.0') $true)).Action -eq 'Reuse') 'not reuse'}
Check 'missing Utilities uses private tools' {$p=Get-OfflineTapPlan (Inventory @('9.27.0.0'));Assert ($p.Action -eq 'Reuse' -and $p.Utilities -eq 'BundledPrivate') 'reinstalled shared package'}
Check 'newer driver never downgraded' {Assert ((Get-OfflineTapPlan (Inventory @('9.28.0.0'))).Action -eq 'Reuse') 'downgrade'}
Check 'legacy upgrade needs consent' {Assert ((Get-OfflineTapPlan (Inventory @('9.24.7.601'))).RequiresConsent) 'no consent'}
Check 'damaged current dependency needs consent' {$p=Get-OfflineTapPlan (Inventory @('9.27.0.0') $false $true);Assert ($p.Action -eq 'RepairWithConsent' -and $p.RequiresConsent) 'unsafe repair'}
Check 'unknown driver blocked' {$blocked=$false;try{Get-OfflineTapPlan (Inventory @($null))|Out-Null}catch{$blocked=$true};Assert $blocked 'accepted unknown'}
Check 'mixed old and newer driver blocked' {$blocked=$false;try{Get-OfflineTapPlan (Inventory @('9.24.7.601','9.28.0.0'))|Out-Null}catch{$blocked=$true};Assert $blocked 'accepted mixed downgrade'}
Check 'damaged newer driver blocked' {$blocked=$false;try{Get-OfflineTapPlan (Inventory @('9.28.0.0') $false $true)|Out-Null}catch{$blocked=$true};Assert $blocked 'downgraded damaged newer'}
Check 'package with no active adapter is detected' {$i=Inventory;$i.PackageVersion=[version]'9.27.0.0';Assert ((Get-OfflineTapPlan $i).Action -eq 'Reuse') 'package ignored'}
Check 'newer SYS prevents downgrade despite stale registry' {$i=Inventory @('9.24.7.601');$i.SystemVersion=[version]'9.28.0.0';$blocked=$false;try{Get-OfflineTapPlan $i|Out-Null}catch{$blocked=$true};Assert $blocked 'downgraded newer SYS'}
function Scenario([string]$Name,$Before,$After,[int]$ExitCode,[bool]$Consent,[bool]$ShouldPass,[int]$ExpectedLaunches){
 Check $Name {
  & {
   $script:probe=@{count=0;inventoryReads=0;before=$Before;after=$After;code=$ExitCode}
   function Assert-OfflineTapBundle {param($Source) @{Root='C:\offline tap';Version=[version]'9.27.0.0';Tool='C:\tapctl.exe'}}
   function Get-TapDriverInventory {$script:probe.inventoryReads++;if($script:probe.inventoryReads -eq 1){$script:probe.before}else{$script:probe.after}}
   function Start-Process {param($FilePath,$ArgumentList,[switch]$Wait,[switch]$PassThru,$WindowStyle)
    Assert ($FilePath -eq 'C:\offline tap\tap-windows.exe' -and $ArgumentList -eq '/S /SELECT_UTILITIES=1' -and $Wait -and $PassThru -and $WindowStyle -eq 'Hidden') 'wrong silent protocol'
    $script:probe.count++;@{ExitCode=$script:probe.code}
   }
   $passed=$true;try{Invoke-OfflineTapInstall -Source 'C:\source' -AllowSharedRepair:$Consent|Out-Null}catch{$passed=$false;if($ShouldPass){throw}}
   Assert ($passed -eq $ShouldPass) "wrong result $Name"
   Assert ($script:probe.count -eq $ExpectedLaunches) 'wrong installer launches'
  }
 }
}
$fresh=Inventory;$ready=Inventory @('9.27.0.0') $true;$old=Inventory @('9.24.7.601') $true
Scenario 'fresh silent install and re-detect' $fresh $ready 0 $false $true 1
Scenario 'reuse executes no installer' $ready $ready 0 $false $true 0
Scenario 'no consent executes no installer' $old $ready 0 $false $false 0
Scenario 'explicit upgrade executes once' $old $ready 0 $true $true 1
Scenario 'failed installer fails closed' $fresh $ready 5 $false $false 1
Scenario 'zero exit without healthy dependency fails' $fresh $fresh 0 $false $false 1
Scenario 'reboot exit does not falsely pass' $fresh $ready 3010 $false $false 1
$id=[guid]'00000000-0000-0000-0000-000000000001'
$adapter=@{InterfaceGuid=$id;PnPDeviceID='ROOT\NET\0001';Name='renamed by user'}
$owner=@{owner='AuroraDrop';created=$true;guid=[string]$id;pnpDeviceId='ROOT\NET\0001'}
Check 'owned renamed adapter removable' {Assert (@(Get-OwnedTapForRemoval @($adapter) @($id) $owner).Count -eq 1) 'ownership lost on rename'}
Check 'unmarked canonical adapter preserved' {Assert (@(Get-OwnedTapForRemoval @($adapter) @($id) $null).Count -eq 0) 'name-based removal'}
Check 'reused adapter preserved' {$o=$owner.Clone();$o.created=$false;Assert (@(Get-OwnedTapForRemoval @($adapter) @($id) $o).Count -eq 0) 'removed reused'}
Check 'PnP identity must match' {$o=$owner.Clone();$o.pnpDeviceId='ROOT\NET\0002';Assert (@(Get-OwnedTapForRemoval @($adapter) @($id) $o).Count -eq 0) 'wrong PnP removed'}
Check 'ComponentId must still match' {Assert (@(Get-OwnedTapForRemoval @($adapter) @() $owner).Count -eq 0) 'non-TAP removed'}
@{utc=[DateTime]::UtcNow.ToString('o');passed=$checks.Count;failed=0;realInstall='Pending - isolated Windows environment unavailable';checks=@($checks.ToArray())}|
 ConvertTo-Json -Depth 7|Set-Content -LiteralPath $OutFile -Encoding UTF8
Write-Output "Passed $($checks.Count) mocked-OS checks; real installation Pending"
