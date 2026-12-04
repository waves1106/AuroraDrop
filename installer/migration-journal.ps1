# SPDX-License-Identifier: GPL-2.0-only
# Journal only public runtime payloads. Never enumerate user profiles, credentials or keys.
function Get-LifecycleServiceOwner {
 param($Service)
 if(-not $Service){return $null}
 $raw=[string]$Service.PathName
 if($raw -match '^"([^"\r\n]+\.exe)"\s*$'){$exe=$Matches[1]}
 elseif($raw -match '^[^"\r\n]+\.exe$'){$exe=$raw}
 else{throw '服务命令行无法安全识别 / Service command line cannot be safely identified.'}
 $exe=[IO.Path]::GetFullPath($exe)
 if(-not(Test-Path -LiteralPath $exe -PathType Leaf)){throw "残留服务的程序缺失，请人工核实 / Residual service executable is missing: $exe"}
 $product=[Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductName
 if($product -notmatch '(?i)(nekodrop|auroradrop)'){throw '共享服务所有者未知，拒绝覆盖 / Unknown shared service owner; refusing replacement.'}
 if($Service.StartName -and $Service.StartName -notin @('LocalSystem','NT AUTHORITY\SYSTEM')){throw '服务使用自定义账户，拒绝自动迁移 / Service uses a custom account; manual migration required.'}
 [pscustomobject]@{Executable=$exe;Root=(Split-Path $exe);PathName=$raw;State=$Service.State;StartMode=$Service.StartMode;Product=$product}
}

function New-LifecycleJournal {
 param([string]$Source,[string]$Target,[string]$Directory,$Owner)
 if(Test-Path -LiteralPath $Directory){throw 'Journal directory already exists; preserving it.'}
 [void][IO.Directory]::CreateDirectory($Directory)
 $files=@()
 $base=[IO.Path]::GetFullPath($Source).TrimEnd('\')+'\'
 foreach($file in Get-ChildItem -LiteralPath $Source -Recurse -File){
  $relative=$file.FullName.Substring($base.Length)
  if($relative -match '(?i)(^|[\\/])(keys|certs|credentials|profiles)([\\/]|$)|\.(pfx|p12|pem|key)$'){continue}
  $existing=Join-Path $Target $relative
  if(Test-Path -LiteralPath $existing -PathType Leaf){
   $saved=Join-Path "$Directory/public-payload" $relative
   [void][IO.Directory]::CreateDirectory((Split-Path $saved));Copy-Item -LiteralPath $existing -Destination $saved
   $files+=$relative
  }
 }
 $journal=[pscustomobject]@{status='prepared';target=[IO.Path]::GetFullPath($Target);owner=$Owner;files=$files;prepared=[DateTimeOffset]::Now.ToString('o');scope='Public runtime payload and service metadata only; no profile/credential copy'}
 $journal|ConvertTo-Json -Depth 5|Set-Content -LiteralPath "$Directory/journal.json" -Encoding utf8
 $journal
}

function Restore-LifecyclePublicPayload {
 param([string]$Directory)
 $journal=Get-Content -LiteralPath "$Directory/journal.json" -Raw|ConvertFrom-Json
 $root=[IO.Path]::GetFullPath($journal.target).TrimEnd('\')+'\'
 foreach($relative in $journal.files){
  $target=[IO.Path]::GetFullPath((Join-Path $root $relative))
  if(-not $target.StartsWith($root,[StringComparison]::OrdinalIgnoreCase)){throw 'Journal target escapes installation directory'}
  if(Test-Path -LiteralPath $target -PathType Leaf){$failed=Join-Path "$Directory/failed-overlay" $relative;[void][IO.Directory]::CreateDirectory((Split-Path $failed));if(Test-Path -LiteralPath $failed){throw 'Failed overlay backup exists'};Copy-Item -LiteralPath $target -Destination $failed}
  Copy-Item -LiteralPath (Join-Path "$Directory/public-payload" $relative) -Destination $target -Force
 }
 # Newly introduced files and shared driver/certificate/firewall resources are preserved,
 # never deleted speculatively. Their rollback still needs clean-VM acceptance.
 $journal
}
