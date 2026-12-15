# SPDX-License-Identifier: GPL-2.0-only
# Offline fixtures only. Real ACL evaluation is tested separately from simulated SCM entries.
param([Parameter(Mandatory)][string]$OldStage,[Parameter(Mandatory)][string]$ServiceBuild,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
$install=Join-Path (Split-Path $PSScriptRoot) 'installer'
. (Join-Path $install 'native-tools.ps1')
. (Join-Path $install 'migration-journal.ps1')
. (Join-Path $install 'native-signing.ps1')
$base=[IO.Path]::GetFullPath($Output)
if(Test-Path -LiteralPath $base){throw 'Select a fresh test directory'}
[void][IO.Directory]::CreateDirectory($base)
$all=New-Object 'System.Collections.Generic.List[object]'
function Test-Outcome($Name,$Expected,[scriptblock]$Action){
 $actual='allowed'
 try{& $Action|Out-Null}catch{$actual=$_.Exception.Message}
 $pass=if($Expected -eq 'allowed'){$actual -eq 'allowed'}else{$actual -match $Expected}
 $all.Add([pscustomobject]@{name=$Name;expected=$Expected;actual=$actual;pass=$pass})
 if(!$pass){Write-Output "FAIL $Name $actual"}
}
function New-LegacySample($Folder,$State='complete',$Version='1.0.2',$Source=$OldStage){
 $dir=Join-Path $base $Folder
 [void][IO.Directory]::CreateDirectory($dir)
 foreach($file in 'NekoDropService.exe','NekoDropService.dll'){
  Copy-Item -LiteralPath (Join-Path $Source $file) -Destination $dir
 }
 @{status=$State;target=$dir;version=$Version;completed='2026-12-15'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $dir 'auroradrop-install-complete.json') -Encoding utf8
 $dir
}
function New-TestOwner($dir){
 [pscustomobject]@{PathName=('"'+(Join-Path $dir 'NekoDropService.exe')+'"');StartName='LocalSystem';StartMode='Auto';State='Running'}
}
function Get-CimInstance($ClassName,$Filter){
 if($ClassName -ne 'Win32_Service' -or $Filter -ne "Name='NekoDropService'"){throw 'unexpected query'}
 $script:mockService
}
$old=New-LegacySample 'old version'
$new=New-LegacySample 'new' 'complete' '1.1.0' $ServiceBuild
$fresh=Join-Path $base 'fresh'
$partial=New-LegacySample 'partial' 'pending'
$bad=New-LegacySample 'mismatched'
[IO.File]::AppendAllText((Join-Path $bad 'NekoDropService.dll'),'fixture')
Test-Outcome 'real Program Files policy' 'allowed' { Assert-AuroraProtectedRoot $env:ProgramFiles }
Test-Outcome 'real ordinary user folder rejected' 'unverified owner|unsafe write' { Assert-AuroraProtectedRoot $base }
$script:mockService=$null
Test-Outcome 'drive root' 'drive-root' { Assert-LifecycleTarget 'C:\' }
Test-Outcome 'missing identity rejected' 'allowed' { if(Test-AuroraTrustMatch $null $null){throw 'bad match'} }
$leaf=[pscustomobject]@{Thumbprint=('a'*40);RawData=[byte[]](1,2)}
$foreign=[pscustomobject]@{Thumbprint=('a'*40);RawData=[byte[]](1,3)}
Test-Outcome 'same thumbprint different DER rejected' 'allowed' { if(Test-AuroraTrustMatch $foreign $leaf){throw 'bad match'} }
Test-Outcome 'owner bytes match' 'allowed' { if(!(Test-AuroraTrustMatch $leaf $leaf)){throw 'match failed'} }
# Model protected roots for the rest. No ACL writes or live services.
function Assert-AuroraProtectedRoot([string]$Directory){
 if(!$Directory){throw 'empty path'}
 if($Directory -eq $script:unsafeFixture){throw 'unprotected dependency'}
}
$script:unsafeFixture=Join-Path $new 'nested\library.dll'
[void][IO.Directory]::CreateDirectory((Split-Path $script:unsafeFixture -Parent))
'fixture'|Set-Content -LiteralPath $script:unsafeFixture
Test-Outcome 'unprotected nested dependency' 'unprotected dependency' { Assert-AuroraServiceTree $new }
$script:unsafeFixture=$null
Test-Outcome 'clean' 'allowed' { Assert-LifecycleTarget $fresh }
Test-Outcome 'missing service' 'AURORA_NEW_DIRECTORY_REQUIRED' { Assert-LifecycleTarget $old }
Test-Outcome 'missing service uninstall' 'Cannot uninstall' { Assert-LifecycleTarget $old -Uninstall }
Test-Outcome 'incomplete transaction' 'Incomplete or mismatched' { Assert-LifecycleTarget $partial }
Test-Outcome 'service bytes do not match' 'Unrecognized service build' { Assert-LifecycleTarget $bad }
$script:mockService=New-TestOwner $old
Test-Outcome 'consistent legacy record' 'allowed' { Assert-LifecycleTarget $old }
[void][IO.Directory]::CreateDirectory((Join-Path $old 'appleid'))
Test-Outcome 'retired worker folder' 'AURORA_NEW_DIRECTORY_REQUIRED' { Assert-LifecycleTarget $old }
Test-Outcome 'no migration consent' 'Shared NekoDropService belongs' { Assert-LifecycleTarget $fresh }
Test-Outcome 'verified migration to empty location' 'allowed' { Assert-LifecycleTarget $fresh -AllowServiceSwitch }
Test-Outcome 'migration cannot overlay stale target' 'AURORA_NEW_DIRECTORY_REQUIRED' { Assert-LifecycleTarget $new -AllowServiceSwitch }
Test-Outcome 'nested target' 'Nested installation' { Assert-LifecycleTarget (Join-Path $old 'nested') -AllowServiceSwitch }
$script:mockService.StartName='other'
Test-Outcome 'custom account' 'custom account' { Assert-LifecycleTarget $fresh -AllowServiceSwitch }
$script:mockService=New-TestOwner $bad
Test-Outcome 'consent cannot override unknown build' 'Unrecognized service build' { Assert-LifecycleTarget $fresh -AllowServiceSwitch }
$script:mockService=New-TestOwner $new
Test-Outcome 'candidate upgrade' 'allowed' { Assert-LifecycleTarget $new }
Test-Outcome 'candidate uninstall owner' 'allowed' { Assert-LifecycleTarget $new -Uninstall }
$script:mockService=$null
$boot=Join-Path $base 'bootstrap'
[void][IO.Directory]::CreateDirectory($boot)
'fixture'|Set-Content -LiteralPath (Join-Path $boot 'unins000.dat')
Test-Outcome 'bootstrap before extraction' 'Incomplete or unrecognized' { Assert-LifecycleTarget $boot }
Test-Outcome 'bootstrap after extraction' 'allowed' { Assert-LifecycleTarget $boot -AllowInnoBootstrap }
$journal=Join-Path $base 'journal'
Test-Outcome 'wrong rollback destination' 'Unexpected journal destination' {
 $backup=Join-Path $base 'second-journal'
 New-LifecycleJournal -Source $new -Target $old -Directory $backup -Owner $null
 Restore-LifecyclePublicPayload $backup -ExpectedTarget $new
}
Test-Outcome 'damaged backup rejected before writes' 'Damaged rollback backup' {
 $file=Join-Path $base 'second-journal/public-payload/NekoDropService.dll'
 [IO.File]::AppendAllText($file,'damage')
 Restore-LifecyclePublicPayload (Join-Path $base 'second-journal') -ExpectedTarget $old
}
Test-Outcome 'journal restoration with overlay preservation' 'allowed' {
 $file=Join-Path $old 'NekoDropService.dll'
 $hash=(Get-FileHash -LiteralPath $file).Hash
 New-LifecycleJournal -Source $new -Target $old -Directory $journal -Owner $null
 [IO.File]::AppendAllText($file,'simulated-change')
 Restore-LifecyclePublicPayload $journal -ExpectedTarget $old
 if((Get-FileHash -LiteralPath $file).Hash -ne $hash -or !(Test-Path -LiteralPath (Join-Path $journal 'failed-overlay/NekoDropService.dll'))){throw 'restore failed'}
}
Test-Outcome 'repeat restore cannot destroy evidence' 'Failed overlay backup exists|already restored' { Restore-LifecyclePublicPayload $journal }
$all|ConvertTo-Json -Depth 3|Set-Content -LiteralPath (Join-Path $base 'results.json') -Encoding utf8
"$($all.Count) cases, $(@($all|Where-Object {!$_.pass}).Count) failures"
if(@($all|Where-Object {!$_.pass}).Count){exit 1}
