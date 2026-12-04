param([Parameter(Mandatory)][string]$OutDir,[Parameter(Mandatory)][string]$ServiceFixture)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Preserving previous fixture'}
[void][IO.Directory]::CreateDirectory($OutDir)
$repo=Split-Path $PSScriptRoot -Parent
. "$repo/installer/migration-journal.ps1"
. "$repo/installer/native-tools.ps1"
$checks=@()
function Check([string]$Name,[scriptblock]$Action){& $Action;$script:checks+=@{name=$Name;passed=$true;scope='Isolated files/public metadata; no service, driver, registry or firewall mutation'}}
Check 'journal restores an overwritten public payload and preserves failed candidate' {
 $source=Join-Path $OutDir 'source';$target=Join-Path $OutDir 'target';[void][IO.Directory]::CreateDirectory($source);[void][IO.Directory]::CreateDirectory($target)
 [IO.File]::WriteAllText("$source/app.txt",'new candidate');[IO.File]::WriteAllText("$target/app.txt",'old payload')
 $journal=Join-Path $OutDir 'journal';$record=New-LifecycleJournal -Source $source -Target $target -Directory $journal -Owner $null
 [IO.File]::WriteAllText("$target/app.txt",'new candidate')
 [void](Restore-LifecyclePublicPayload $journal)
 if((Get-Content "$target/app.txt" -Raw) -ne 'old payload' -or (Get-Content "$journal/failed-overlay/app.txt" -Raw) -ne 'new candidate'){throw 'Rollback did not retain both payloads'}
}
Check 'residual and unknown service owners are refused' {
 $caught=0
 foreach($path in @((Join-Path $OutDir 'missing.exe'),"$env:windir/System32/WindowsPowerShell/v1.0/powershell.exe")){
  try{[void](Get-LifecycleServiceOwner ([pscustomobject]@{PathName=('"'+$path+'"');StartName='LocalSystem';State='Stopped';StartMode='Auto'}))}catch{$caught++}
 }
 if($caught -ne 2){throw 'Unknown/residual owner accepted'}
}
Check 'known service metadata can be identified without reading credentials' {
 $owner=Get-LifecycleServiceOwner ([pscustomobject]@{PathName=('"'+[IO.Path]::GetFullPath($ServiceFixture)+'"');StartName='LocalSystem';State='Stopped';StartMode='Auto'})
 if(-not $owner -or $owner.Product -notmatch 'nekodrop|auroradrop'){throw 'Known service owner not recognized'}
}
Check 'custom service accounts require manual migration' {
 $caught=$false;try{[void](Get-LifecycleServiceOwner ([pscustomobject]@{PathName=('"'+[IO.Path]::GetFullPath($ServiceFixture)+'"');StartName='fixture-account';State='Stopped';StartMode='Auto'}))}catch{$caught=$true}
 if(-not $caught){throw 'Custom account accepted'}
}
Check 'native and WOW64 resolver select explicit system directories' {
 $windows=Join-Path $OutDir 'mock-windows'
 foreach($name in @('System32','Sysnative')){[void][IO.Directory]::CreateDirectory("$windows/$name");[IO.File]::WriteAllText("$windows/$name/sc.exe",'inert fixture; never executed')}
 $native=Resolve-NativeSystemTool sc.exe -WindowsRoot $windows -Is64BitOS $true -Is64BitProcess $true
 $wow=Resolve-NativeSystemTool sc.exe -WindowsRoot $windows -Is64BitOS $true -Is64BitProcess $false
 if($native -notmatch 'System32' -or $wow -notmatch 'Sysnative'){throw 'Native resolver regression'}
}
$checks|ConvertTo-Json -Depth 4|Set-Content -LiteralPath "$OutDir/results.json" -Encoding utf8
