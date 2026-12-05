# SPDX-License-Identifier: GPL-2.0-only
# Embedded by Inno: elevation has happened; secure TEMP before restart.
param([Parameter(Mandatory)][string]$Setup,[Parameter(Mandatory)][string]$ArgumentsFile)
$ErrorActionPreference='Stop'
if(-not [Environment]::Is64BitProcess){throw 'Native 64-bit bootstrap required'}
$parent=$env:ProgramData;$cursor=$parent
while($cursor){if((Test-Path -LiteralPath $cursor) -and ((Get-Item -LiteralPath $cursor -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)){throw "Reparse point refused: $cursor"};$cursor=Split-Path $cursor -Parent}
$acl=New-Object Security.AccessControl.DirectorySecurity
$acl.SetAccessRuleProtection($true,$false)
foreach($sid in @('S-1-5-18','S-1-5-32-544')){
  $identity=New-Object Security.Principal.SecurityIdentifier($sid)
  $rule=New-Object Security.AccessControl.FileSystemAccessRule($identity,'FullControl','ContainerInherit,ObjectInherit','None','Allow')
  $acl.AddAccessRule($rule)
}
$work=Join-Path $parent ('AuroraDrop-Setup-'+[guid]::NewGuid().ToString('N'))
if(Test-Path -LiteralPath $work){throw 'Fresh protected bootstrap directory required'}
# Framework overload supplies the ACL at creation, before any extraction.
[void][IO.Directory]::CreateDirectory($work,$acl)
$temp=Join-Path $work 'temp';[void][IO.Directory]::CreateDirectory($temp,$acl)
$env:TEMP=$temp;$env:TMP=$temp
function Quote-Native([string]$value){
  '"'+[regex]::Replace([regex]::Replace($value,'(\\*)"','$1$1\"'),'(\\+)$','$1$1')+'"'
}
$forward=@(Get-Content -LiteralPath $ArgumentsFile -Encoding UTF8)
if(@($forward|Where-Object {$_ -match '^/AURORATEMPROOT='}).Count){throw 'Unexpected duplicate bootstrap root'}
$forward+=@('/AURORATEMPROOT='+$temp)
if(-not @($forward|Where-Object {$_ -match '^/LOG(?:=|$)'}).Count){$forward+='/LOG='+ (Join-Path $work 'setup.log')}
$line=($forward|ForEach-Object {Quote-Native $_}) -join ' '
@{setup=$Setup;sha256=(Get-FileHash -LiteralPath $Setup).Hash;arguments=$forward;temp=$temp;process64=$true}|
  ConvertTo-Json|Set-Content -LiteralPath (Join-Path $work 'bootstrap.json') -Encoding UTF8
$window=if(@($forward|Where-Object {$_ -match '^/(?:VERYSILENT|SILENT|AURORACHECKONLY|AURORAPROBE)(?:=|$)'}).Count){'Hidden'}else{'Normal'}
$process=Start-Process -FilePath $Setup -ArgumentList $line -WindowStyle $window -PassThru -Wait
exit $process.ExitCode
