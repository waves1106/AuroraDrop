param([Parameter(Mandatory)][string]$Client,[Parameter(Mandatory)][string]$Service,[Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutDir){throw 'Use a new test output directory'}
[void][IO.Directory]::CreateDirectory($OutDir)
$checks=@()
foreach($flag in @('--symphony-selftest','--aurora-selftest','--localization-selftest','--wifi-portal-selftest','--quick-mode-selftest','--device-roster-selftest','--quickshare-selftest','--protocol-host-selftest','--modules-selftest','--relay-selftest','--update-selftest','--drag-float-selftest')) {
  $arguments=@($flag);if($flag -eq '--symphony-selftest'){$arguments+=@('--output',"$OutDir/symphony")}
  $p=Start-Process -FilePath $Client -ArgumentList $arguments -PassThru -Wait -WindowStyle Hidden
  if($p.ExitCode){throw "$flag failed: $($p.ExitCode)"}
  $checks+=@{test=$flag;exit=$p.ExitCode}
}
$p=Start-Process -FilePath $Service -ArgumentList '--selftest' -PassThru -Wait -WindowStyle Hidden
if($p.ExitCode){throw 'Service offline selftest failed'}
$checks+=@{test='service offline';exit=$p.ExitCode}
$checks | ConvertTo-Json | Set-Content -LiteralPath "$OutDir/results.json" -Encoding UTF8
