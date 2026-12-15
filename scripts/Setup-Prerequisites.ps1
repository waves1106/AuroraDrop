# SPDX-License-Identifier: GPL-2.0-only
# Compatibility launcher. The embedded offline dependency is handled by Setup.
param([string]$Target,[string]$Bootstrap)
throw 'System deployment is unavailable in the AuroraDrop 1.1.0 source release.'
$ErrorActionPreference='Stop'
. (Join-Path $Bootstrap 'native-tools.ps1')
. (Join-Path $Bootstrap 'migration-journal.ps1')
Add-Type -AssemblyName PresentationFramework
. (Join-Path $Bootstrap 'offline-tap.ps1')
$plan=Get-OfflineTapPlan (Get-TapDriverInventory)
if($plan.RequiresConsent){
 $answer=[Windows.MessageBox]::Show("共享 TAP 需要升级或修复，可能影响其他 VPN；请先关闭 VPN。是否授权内置依赖离线修复？`nShared TAP repair may affect other VPNs. Close VPNs first. Allow bundled offline repair?",'AuroraDrop',[Windows.MessageBoxButton]::YesNo,[Windows.MessageBoxImage]::Warning)
 if($answer -ne 'Yes'){throw 'TAP repair declined before changes'}
 'ALLOW_TAP_REPAIR'
}
$service=Get-CimInstance Win32_Service -Filter "Name='NekoDropService'"
$owner=Get-LifecycleServiceOwner $service
if($owner -and $owner.Executable -ine (Join-Path $Target 'NekoDropService.exe')){
 $answer=[Windows.MessageBox]::Show("已有共享服务属于：$($owner.Executable)`n继续会停止旧程序并迁移到 AuroraDrop；保留原目录，并在受保护日志目录建立公共运行时恢复记录。不会复制账户凭据或个人音频。共享驱动、证书、防火墙的完整回滚仍需纯净环境验收。`n`nAn existing shared service belongs to the path above. Continue with an explicit service migration? Original files are retained; public payload/service metadata are journaled. Full shared-resource rollback remains NO-GO pending clean-VM acceptance.",'AuroraDrop',[Windows.MessageBoxButton]::YesNo,[Windows.MessageBoxImage]::Warning)
 if($answer -ne 'Yes'){throw 'Service migration declined before changes'}
 'ALLOW_SERVICE_SWITCH'
}
