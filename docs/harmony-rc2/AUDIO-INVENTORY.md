# 默认音频清单

| 文件 | 相对安装路径 | 时长 | 大小 | SHA256 | 授权 |
|---|---|---:|---:|---|---|
| Arrival.wav | `<应用目录>/Sounds/Arrival.wav` | 1.3s | 114704 | `b31fdccbb7b93d7c51fdbe88d8fae78df0450274130d1dc22718aa4e917311fc` | 原创合成 PCM，CC0 1.0 |
| Completion.wav | `<应用目录>/Sounds/Completion.wav` | 4.8s | 423404 | `e61a4f0ebe15f5cf551a1472fd7cef61bd0585288640bca64bdc2394dfd699db` | 原创合成 PCM，CC0 1.0 |

生成器：scripts/generate-harmony-sounds.py；许可：app/assets/sounds/LICENSE.txt；无个人演示音频、采样或 aurora.local.json。运行路径通过 AppContext.BaseDirectory 解析。自定义导入保存在 `%LOCALAPPDATA%/AuroraDrop/Sounds/Imports`，升级/卸载脚本不处理该 Aurora 用户目录。

实际 MediaPlayer 测试：到达、完成、自定义、丢失自定义回退、静音、播放中关闭声音、损坏音频纯视觉共 7 场景通过；到达/完成交替 50 次通过，测试音量为零。保留 rc.1 完成音效非零音量实际播放记录。人工听感、真实任务声光同步、实际安装后及新 Windows 账户路径、卸载/升级保留实测：Pending。
