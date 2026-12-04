# SPDX-License-Identifier: GPL-2.0-only
# Invoked by the interactive setup launcher after elevation. Never downloads or installs a dependency silently.
param([string]$Target,[string]$Bootstrap)
$ErrorActionPreference='Stop'
. (Join-Path $Bootstrap 'native-tools.ps1')
. (Join-Path $Bootstrap 'migration-journal.ps1')
Add-Type -AssemblyName PresentationFramework
$ready=$false
for($attempt=0;$attempt -lt 5;$attempt++){
 try{[void](Assert-TapPrerequisite);$ready=$true;break}
 catch{
  $message="需要官方 TAP-Windows + Utilities。是：打开官方网站；否：安装完成后重新检测；取消：安全退出。`n`nOfficial TAP-Windows + Utilities is required. Yes: official download page. No: retry detection after installation. Cancel: exit without installation.`n`n$($_.Exception.Message)"
  $answer=[Windows.MessageBox]::Show($message,'AuroraDrop',[Windows.MessageBoxButton]::YesNoCancel,[Windows.MessageBoxImage]::Information)
  if($answer -eq 'Cancel'){throw 'Setup cancelled before system changes'}
  if($answer -eq 'Yes'){Start-Process 'https://build.openvpn.net/downloads/releases/'}
 }
}
if(-not $ready){throw 'TAP 检测未通过 / TAP prerequisite is still missing or invalid'}
$service=Get-CimInstance Win32_Service -Filter "Name='NekoDropService'"
$owner=Get-LifecycleServiceOwner $service
if($owner -and $owner.Executable -ine (Join-Path $Target 'NekoDropService.exe')){
 $answer=[Windows.MessageBox]::Show("已有共享服务属于：$($owner.Executable)`n继续会停止旧程序并迁移到 AuroraDrop；保留原目录，并在受保护日志目录建立公共运行时恢复记录。不会复制账户凭据或个人音频。共享驱动、证书、防火墙的完整回滚仍需纯净环境验收。`n`nAn existing shared service belongs to the path above. Continue with an explicit service migration? Original files are retained; public payload/service metadata are journaled. Full shared-resource rollback remains NO-GO pending clean-VM acceptance.",'AuroraDrop',[Windows.MessageBoxButton]::YesNo,[Windows.MessageBoxImage]::Warning)
 if($answer -ne 'Yes'){throw 'Service migration declined before changes'}
 'ALLOW_SERVICE_SWITCH'
}
