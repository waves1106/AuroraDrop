# 默认音效定位确认

开发者于 2026-12-05 再次明确：以下两份素材是 AuroraDrop 的**默认音效**，不是个人音效或用户自定义音效。

| 软件用途 | 候选运行时文件 | 原始素材 | SHA-256 |
|---|---|---|---|
| 默认启动／到达 | Sounds/Arrival.mp3 | HomePod-startup-reference.mp3 | d2aaa78b38691b4683ca3e6f7e4a4b923ff86c5b0c04cbbc8d52e1dbabcc1b98 |
| 默认完成 | Sounds/Completion.mp3 | haruudu-a-polished-modern-futuristic-logo-sound-intro-for-a-tech-startup-535508.mp3 | 9e926de501f2c5cdabd38754b7a87bff0973731e85641b739f8a877840e927fe |

完整本地 rc.3 和离线安装候选已经包含这两个默认资源，不要求用户手动导入，不依赖 aurora.local.json。原有 CC0 WAV 用作资源缺失时的应急兜底；保留自定义导入、音量及静音能力，不改变已指定的默认音色。

“默认用途”和“第三方再分发许可”分别记录。许可审计的状态不改变它们作为软件默认资源的定位，也不能把未附这些文件的源码审查分支冒称为完整候选源码。历史说明中把它们称作个人 MP3 的措辞以本确认文档为准。

本次仅修正说明及审查工具的分类提示；不更换音频，不重编译客户端或 Shader，不虚构新的应用构建。真实任务的声光同步和人工听感验收继续使用原有独立记录。
