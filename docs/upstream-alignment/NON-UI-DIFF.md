# NekoDrop v2.6.6 非 UI 差异逐项报告

共 289 项，当前内容一致 214 项；其余分类见 JSON。文本一致只忽略 UTF-8 BOM 和换行，不冒称逐字节一致。服务 C#、MT7922/MT7921 及多数驱动源码沿用上游；没有另起通信/驱动/服务架构。

技术参考为实际下载的 v2.6.6 完整源码、正式 Release、构建工作流、依赖脚本和安装/恢复脚本。完整原文及 Release 校验记录放在交付证据中。原 59 项提交审查保留，以下直接按当前文件核对。

| 文件 | 当前状态 | 为什么变化 | 是否核心需要 | 功能退化 | 明确依据 | 决策 |
|---|---|---|---|---|---|---|
| .github/workflows/build.yml | upstream-only | 独立品牌构建验证；未复制上游SignPath账户/自动Release发布配置 | 发行保护必要 | 不影响运行时；上游构建/发布工作流原文已归档 | 上游签名账户不可冒用；禁止本轮正式发布 | 恢复engine/report回归；保留Aurora构建与受控发布 |
| .github/workflows/engine-test.yml | different | 恢复上游CI并增加现有发现诊断覆盖层 | 验证必要 | 无 | 现有P0手动发现状态入口保留 | 沿用上游CI，验证附加诊断 |
| .github/workflows/release.yml | upstream-only | 独立品牌构建验证；未复制上游SignPath账户/自动Release发布配置 | 发行保护必要 | 不影响运行时；上游构建/发布工作流原文已归档 | 上游签名账户不可冒用；禁止本轮正式发布 | 恢复engine/report回归；保留Aurora构建与受控发布 |
| .github/workflows/validate.yml | aurora-only | 独立品牌构建验证；未复制上游SignPath账户/自动Release发布配置 | 发行保护必要 | 不影响运行时；上游构建/发布工作流原文已归档 | 上游签名账户不可冒用；禁止本轮正式发布 | 恢复engine/report回归；保留Aurora构建与受控发布 |
| app/service/NekoDrop.Service.csproj | different | Aurora 版本号和发布标识 | 品牌必要 | 无；服务 C# 逻辑与上游一致 | 发行版版本身份 | 保留；不改服务架构 |
| installer/aurora-preview/setup.cpp | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| installer/bootstrap-offline.ps1 | aurora-only | 此前增加自启动包装及安全预检 | 品牌/安全部分必要；自重启不必要 | 本轮取消自重启，恢复Inno直接提权/解包/向导 | 保留迁移同意和64位路径；不要求用户运行PS | 恢复上游主流程；旧bootstrap文件只留历史兼容不再调用 |
| installer/install.ps1 | different | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| installer/migration-journal.ps1 | aurora-only | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| installer/native-lifecycle.iss | aurora-only | 此前增加自启动包装及安全预检 | 品牌/安全部分必要；自重启不必要 | 本轮取消自重启，恢复Inno直接提权/解包/向导 | 保留迁移同意和64位路径；不要求用户运行PS | 恢复上游主流程；旧bootstrap文件只留历史兼容不再调用 |
| installer/native-signing.ps1 | aurora-only | 调用 Windows 自带签名API，替代随安装器分发SDK工具 | 非UI但必要 | 驱动/Shell签名功能保留 | SDK工具分发范围和Windows签名兼容；已有实现已验收 | 保留小型API助手，不扩大为新架构 |
| installer/native-tools.ps1 | aurora-only | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| installer/nekodrop.iss | different | 此前增加自启动包装及安全预检 | 品牌/安全部分必要；自重启不必要 | 本轮取消自重启，恢复Inno直接提权/解包/向导 | 保留迁移同意和64位路径；不要求用户运行PS | 恢复上游主流程；旧bootstrap文件只留历史兼容不再调用 |
| installer/offline-tap.ps1 | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| installer/preflight.ps1 | aurora-only | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| installer/restore.cmd | different | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| installer/restore.ps1 | different | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| installer/setup-tap.ps1 | different | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| installer/signing/AuroraSigning.cpp | aurora-only | 调用 Windows 自带签名API，替代随安装器分发SDK工具 | 非UI但必要 | 驱动/Shell签名功能保留 | SDK工具分发范围和Windows签名兼容；已有实现已验收 | 保留小型API助手，不扩大为新架构 |
| installer/tap-inputs.lock.json | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| installer/uninstall.ps1 | different | 共享服务迁移、所有权、错误前置、原生64位工具路径 | 非UI但必要 | 未删通信能力；依赖错误不再吞掉 | BUG-001/002、共享VPN安全、Windows原生工具兼容 | 仅保留这些有依据的保护；其他安装流程优先上游 |
| iwxradio/src/awdl_policy.h | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| iwxradio/src/awdl_rate.h | upstream-only | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/radio_rtw89_main.cpp | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw8922a.cpp | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw8922a.h | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw89_awdl_ba.h | upstream-only | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw89_mac_phy.cpp | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw89_mac_phy.h | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw89_rx.cpp | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw89_rx.h | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/src/rtw89_txrx.h | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| rtw89radio/tests/rtw89_selftest.cpp | different | 旧基线保留了已验收速率路径，尚未引入 v2.6.6 新的速率/VHT/BA 实验路径 | 否 | 相较 v2.6.6 缺实验性能路径；不宣称获得其性能改进 | 网卡兼容性；新性能实现缺本项目真机验证 | 本轮暂不盲目替换；列明差异并待对应硬件回归 |
| scripts/Setup-Prerequisites.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/Start-AuroraDrop-Setup.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/audit-installation.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/build-installer.ps1 | different | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/build-jpeg2000.ps1 | aurora-only | 通知图标JPEG2000解码的既有OpenJPEG实现 | UI辅助 | 不改变传输文件或AirDrop协议 | 已验收UI解码、BSD许可及对应源码 | 保留，停止其他无必要替换 |
| scripts/build-release.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/build-signing.ps1 | aurora-only | 调用 Windows 自带签名API，替代随安装器分发SDK工具 | 非UI但必要 | 驱动/Shell签名功能保留 | SDK工具分发范围和Windows签名兼容；已有实现已验收 | 保留小型API助手，不扩大为新架构 |
| scripts/build-spectral.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/build-tap-bundle.ps1 | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| scripts/build-tap-utilities.ps1 | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| scripts/check-public-source.py | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/collect-corresponding-source.py | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/collect-rust-notices.py | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/diagnostics/Build-MinimalComposition.ps1 | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/Build-PickerHarness.ps1 | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/MinimalComposition.cpp | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/PickerHarness/.gitignore | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/PickerHarness/NativePickerDriver.cs | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/PickerHarness/PickerHarness.csproj | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/PickerHarness/Program.cs | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/README.md | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/nv-import-trace.py | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/probe-device.py | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/probe-native.py | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/diagnostics/probe-threaded-device.py | aurora-only | 此前GPU/选择器定位工具；不进入用户安装流程 | 验收辅助 | 无运行时影响；历史探针不在本轮执行 | 保留真实复现证据，禁止用其扩大项目 | 保留备份；不新增诊断架构 |
| scripts/generate-harmony-sounds.py | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/package-corresponding-source.py | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/package-harmony-candidate.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/package-offline-tap.ps1 | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| scripts/package-rc2.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/package-rc3.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/patch-discovery.py | aurora-only | 上游mDNS恢复外增加状态查询/受控手动重置 | 既有P0诊断必要 | 不重启网卡或TCP传输；原恢复算法来自上游 | BUG-005已明确要求诊断/恢复入口 | 保留薄覆盖层，不重写协议 |
| scripts/stage-offline-tap.ps1 | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| scripts/start-setup.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/test-discovery-recovery.py | aurora-only | 上游mDNS恢复外增加状态查询/受控手动重置 | 既有P0诊断必要 | 不重启网卡或TCP传输；原恢复算法来自上游 | BUG-005已明确要求诊断/恢复入口 | 保留薄覆盖层，不重写协议 |
| scripts/test-jpeg2000.ps1 | aurora-only | 通知图标JPEG2000解码的既有OpenJPEG实现 | UI辅助 | 不改变传输文件或AirDrop协议 | 已验收UI解码、BSD许可及对应源码 | 保留，停止其他无必要替换 |
| scripts/test-migration-journal.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/test-offline-tap.ps1 | aurora-only | 旧9.24.7安全修复为9.27.0；复用OpenVPN NSIS、DevCon/tapctl | 非UI最小安全兼容 | 恢复Utilities；不降级较新共享驱动 | CVE-2024-1305、共享驱动所有权、防强制全局降级 | 保留9.27最小补丁；恢复上游Utilities/标准卸载；停止额外审计门槛 |
| scripts/test-offline.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/test-signing-powershell.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/test-signing.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |
| scripts/write-production-installer.ps1 | aurora-only | Aurora视觉/默认音效打包、候选保护、源码许可或离线验证工具 | UI/发行或测试辅助 | 不改变服务及无线架构 | 保留指定默认音效、Shader及已有测试；完整源码实际义务 | 保留需要的发行辅助；不把精确编译器和#178当发布条件 |

## 已一致路径

以下路径与 v2.6.6 内容一致，保留上游实现。每项原始 SHA-256 在 NON-UI-DIFF.json 中。

- .github/workflows/report-test.yml
- app/service/Card.cs
- app/service/CardBindings.cs
- app/service/CardCatalog.cs
- app/service/Config.cs
- app/service/ControlPipe.cs
- app/service/Icmp.cs
- app/service/KnownNetworks.cs
- app/service/ModeTransitionSelfTest.cs
- app/service/PassiveWakeGate.cs
- app/service/Program.cs
- app/service/RadioBackends.cs
- app/service/StationTap.cs
- app/service/Supervisor.cs
- app/service/TapMac.cs
- app/service/TapNet.cs
- app/service/WifiSelection.cs
- app/service/Wlan.cs
- app/service/WlanBackup.cs
- app/service/WlanIpv4.cs
- driver/common/README.md
- driver/common/dma_buffer_view.h
- driver/common/tests/CMakeLists.txt
- driver/common/tests/wdf_common_buffer_test.c
- driver/common/wdf_common_buffer.h
- driver/regproxy/build.ps1
- driver/regproxy/regproxy.c
- driver/regproxy/regproxy_ioctl.h
- driver/regproxy/winawdl_regproxy.inf
- installer/ChineseSimplified.isl
- installer/ChineseTraditional.isl
- installer/airdrop-beacon.ps1
- installer/huaweishare/huaweishare-bridge.py
- installer/huaweishare/shims/engine.py
- installer/huaweishare/shims/motion_photos.py
- installer/huaweishare/shims/network_routes.py
- installer/huaweishare/shims/received_files.py
- installer/huaweishare/win_compat.py
- installer/nekodrop_identity.py
- installer/quickshare-bridge.py
- installer/report.cmd
- installer/report.ps1
- installer/sparse/AppxManifest.xml
- iwxradio/CMakeLists.txt
- iwxradio/src/awdl_fcs.h
- iwxradio/src/awdl_schedule.h
- iwxradio/src/cards.h
- iwxradio/src/coex_plan.h
- iwxradio/src/compat.h
- iwxradio/src/crypto.cpp
- iwxradio/src/crypto.h
- iwxradio/src/dma.cpp
- iwxradio/src/dma.h
- iwxradio/src/dma_runs.h
- iwxradio/src/fw.cpp
- iwxradio/src/fw.h
- iwxradio/src/iwx.cpp
- iwxradio/src/iwx.h
- iwxradio/src/iwx_channel.h
- iwxradio/src/iwx_listener.h
- iwxradio/src/iwx_mld.h
- iwxradio/src/iwx_pci.h
- iwxradio/src/iwx_rx_ba.h
- iwxradio/src/iwx_scan.cpp
- iwxradio/src/iwx_soc.h
- iwxradio/src/iwx_sta.cpp
- iwxradio/src/iwxreg.h
- iwxradio/src/kdev.cpp
- iwxradio/src/kdev.h
- iwxradio/src/pipe_server.h
- iwxradio/src/plat.h
- iwxradio/src/plat_win.cpp
- iwxradio/src/proxy.cpp
- iwxradio/src/proxy.h
- iwxradio/src/radio_backend.h
- iwxradio/src/radio_link.h
- iwxradio/src/radio_main.cpp
- iwxradio/src/radio_shm.h
- iwxradio/src/rx_reorder.cpp
- iwxradio/src/rx_reorder.h
- iwxradio/src/sta_device.h
- iwxradio/src/sta_he.h
- iwxradio/src/sta_mac_nat.h
- iwxradio/src/sta_tx_policy.h
- iwxradio/src/sta_yield.h
- iwxradio/src/tap.cpp
- iwxradio/src/tap.h
- iwxradio/src/wifi_sta.cpp
- iwxradio/src/wifi_sta.h
- iwxradio/src/wpa3.cpp
- iwxradio/src/wpa3.h
- iwxradio/tests/radio_backend_test.h
- iwxradio/tests/selftest.cpp
- iwxradio/third_party/iwx/if_iwxreg.h
- kdriver/awdl.cpp
- kdriver/caps.cpp
- kdriver/connect.cpp
- kdriver/datapath.cpp
- kdriver/driver.cpp
- kdriver/hw.cpp
- kdriver/irq.cpp
- kdriver/kdma.cpp
- kdriver/khal.cpp
- kdriver/khal.h
- kdriver/kplat.cpp
- kdriver/kplat.h
- kdriver/kplat_glue.h
- kdriver/kproxy.cpp
- kdriver/nekodrop-wlan.inf
- kdriver/nekoioctl.h
- kdriver/precomp.h
- kdriver/scan.cpp
- kdriver/wdi.cpp
- mtkradio/CMakeLists.txt
- mtkradio/README.md
- mtkradio/src/mtk_dev.cpp
- mtkradio/src/mtk_dev.h
- mtkradio/src/mtk_dma.cpp
- mtkradio/src/mtk_dma.h
- mtkradio/src/mtk_main.cpp
- mtkradio/src/mtk_patch.h
- mtkradio/src/mtk_platform.h
- mtkradio/src/mtk_regs.h
- mtkradio/src/mtk_station.cpp
- mtkradio/src/mtk_station.h
- mtkradio/src/rx_ba_reorder.h
- mtkradio/tests/mtk_patch_test.cpp
- mtkradio/third_party/connac3/LICENSE
- mtradio/CMakeLists.txt
- mtradio/LICENSE.mt76
- mtradio/README.md
- mtradio/scripts/smoke-mt7925.ps1
- mtradio/scripts/smoke-test.ps1
- mtradio/scripts/test-installed.ps1
- mtradio/scripts/test-radio.ps1
- mtradio/scripts/test-station.ps1
- mtradio/src/awdl_policy.h
- mtradio/src/ccmp.cpp
- mtradio/src/ccmp.h
- mtradio/src/dma.cpp
- mtradio/src/dma.h
- mtradio/src/mt7902.cpp
- mtradio/src/mt7902.h
- mtradio/src/mt7902_radio.cpp
- mtradio/src/mt7902_sta.cpp
- mtradio/src/mt7925_nic_reply.h
- mtradio/src/mt7925_radio.cpp
- mtradio/src/mt_regs.h
- mtradio/src/mt_station.cpp
- mtradio/src/mt_station.h
- mtradio/src/pipe_server.h
- mtradio/src/probe_main.cpp
- mtradio/src/proxy.cpp
- mtradio/src/proxy.h
- mtradio/src/radio_link.h
- mtradio/src/radio_mt_main.cpp
- mtradio/src/regproxy_ioctl.h
- mtradio/tests/ccmp_test.cpp
- mtradio/tests/test_awdl_policy.cpp
- mtradio/tests/test_mt7925_nic_reply.cpp
- mtradio/tests/test_mt7925_rx.cpp
- rtw89radio/CMakeLists.txt
- rtw89radio/scripts/give-rtl8922.ps1
- rtw89radio/scripts/take-rtl8922.ps1
- rtw89radio/src/probe_main.cpp
- rtw89radio/src/rtw8922a_power.inc
- rtw89radio/src/rtw89_elm.cpp
- rtw89radio/src/rtw89_elm.h
- rtw89radio/src/rtw89_fw.cpp
- rtw89radio/src/rtw89_fw.h
- rtw89radio/src/rtw89_gain.cpp
- rtw89radio/src/rtw89_gain.h
- rtw89radio/src/rtw89_loopback_frame.h
- rtw89radio/src/rtw89_phy_stage.cpp
- rtw89radio/src/rtw89_phy_stage.h
- rtw89radio/src/rtw89_probe_frame.h
- rtw89radio/src/rtw89_proxy.cpp
- rtw89radio/src/rtw89_proxy.h
- rtw89radio/src/rtw89_radiotap.h
- rtw89radio/src/rtw89_regs.h
- rtw89radio/src/rtw89_rfk.cpp
- rtw89radio/src/rtw89_rfk.h
- rtw89radio/src/rtw89_stage.h
- scripts/build-awdl.ps1
- scripts/build-kdriver.ps1
- scripts/build-radio-mt.ps1
- scripts/build-radio-mtk.ps1
- scripts/build-radio-rtl.ps1
- scripts/build-radio-rtw89.ps1
- scripts/build-radio.ps1
- scripts/compare-engine-tests.py
- scripts/deploy-local.ps1
- scripts/driver-settings.ps1
- scripts/fetch-deps.ps1
- scripts/give-card.ps1
- scripts/kdriver-install.ps1
- scripts/kdriver-restore.ps1
- scripts/package-driver.ps1
- scripts/patch-appleid.py
- scripts/patch-awdl.py
- scripts/patch-engine.py
- scripts/patch-quickshare.py
- scripts/patch-radio-rtl.py
- scripts/quickshare-wheels.txt
- scripts/run-awdl.ps1
- scripts/shared-crypto-wheels.txt
- scripts/stage-huawei.ps1
- scripts/stage-pydeps.ps1
- scripts/stage-quickshare.ps1
- scripts/take-card.ps1
- scripts/test-engine-ci.py
- scripts/test-engine-features.py
- scripts/test-mdns-compat.py
- scripts/toolchain.ps1
