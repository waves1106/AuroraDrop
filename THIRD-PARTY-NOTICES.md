# Third-party notices — AuroraDrop 1.1.0

AuroraDrop retains NekoDrop's original authors, GPL-2.0 license and component notices. This source release integrates NekoDrop v2.9.0, selected Preview fixes and AuroraDrop’s own UI and audiovisual changes. Each component retains its own terms. The table covers source, references and external build inputs. It does not imply that binaries or third-party archives are included.

| Component | Version or source | License and role |
| --- | --- | --- |
| nekodrop | [v2.9.0](https://github.com/zheznanohana/nekodrop/tree/v2.9.0), 5c4c23ae46796fcba5a6d62edcec706f7687c95e | GPL-2.0-only source headers; communication/service/application foundation |
| winawdl | [0db7031589dc2bca03c0893db341176376962047](https://github.com/raph559/winawdl/tree/0db7031589dc2bca03c0893db341176376962047) | MIT / GPL-2.0; separate GPL-3.0 AWDL portions |
| ForbiddenItlwm | [96ff71e0211789239f6fbf6b64ac8e7fd22b41aa](https://github.com/retropineaple/ForbiddenItlwm/tree/96ff71e0211789239f6fbf6b64ac8e7fd22b41aa) | GPL-2.0; Intel firmware has separate redistribution terms |
| devourer | [5392cec53545c352c12bdf42880c4941c844d592](https://github.com/xiaoyueRX/devourer/tree/5392cec53545c352c12bdf42880c4941c844d592) | GPL-2.0; RTL8852 backend |
| OWL / awdld | [da255a70f221784c836d943dd3f243bc798f223b](https://github.com/seemoo-lab/owl/tree/da255a70f221784c836d943dd3f243bc798f223b) | Separate GPL-3.0-or-later AWDL daemon |
| WirDrop | [7c5308ca7fb9ee3d375e4c4ca93f7f9d6a7542a6](https://github.com/JungyoKim/WirDrop/tree/7c5308ca7fb9ee3d375e4c4ca93f7f9d6a7542a6) | MIT; identity format references only. Windows sign-in helpers excluded |
| quickshare-cli-py | [891c73b88720587470cec602bfe5a9cc321ef25a](https://github.com/adityatelange/quickshare-cli-py/tree/891c73b88720587470cec602bfe5a9cc321ef25a) | MIT; separate optional Quick Share worker |
| anDrop | [e16323d9adfc14af0683b5e8f602a14760516e45](https://github.com/TakeruF/androp/tree/e16323d9adfc14af0683b5e8f602a14760516e45) | GPL-3.0-only; separate optional Huawei worker |
| mt76 and connac3 | Notices in mtradio/LICENSE.mt76 and mtkradio/third_party/connac3/LICENSE | BSD-3-Clause / BSD-3-Clause-Clear |
| Firmware | Exact downloads and hashes in scripts/fetch-deps.ps1 | Intel, MediaTek and Realtek redistribution terms; not covered by the root license |
| Wintun | [Official prebuilt license](https://www.wintun.net/) | Unmodified supported DLL under its specific binary license, distinct from GPL source |
| TAP-Windows6 | 9.27.0, external input | GPL-2.0 with the original WDK exception; see the TAP section below |
| libusb (static RTL dependency) | 1.0.30; source archive SHA-512 3251c9f41e900efa13caf981483f46886c8434bf4c30f3fd3073921b06be9977cebcf4a18f7bc46db86e33d7f19752296377be9050abfb8d887ffeb377864647 | LGPL-2.1-or-later; full source and vcpkg recipe required for rebuilding/relinking the GPL RTL executable |
| radiotap-library | 94984dd829a605a2d7af55241145c159607f3b30 | ISC; copyright/permission text included under docs/licenses/runtime |
| OpenJPEG | 2.5.4; source ZIP SHA-256 1048d084b89ac1587e3b0dca00b863a757fed2bc1804c6355eb4bce9090356b7 | BSD-2-Clause; source-built JP2 icon decoder; original license in docs/licenses/runtime/OpenJPEG-2.5.4.txt. CoreJ2K is no longer shipped. |
| .NET / WindowsDesktop / Microsoft.Extensions / CsWinRT | Project/NuGet metadata | Microsoft project licenses, including MIT and SDK-specific grants |
| Python | CPython 3.12.8 | PSF license and original notices |
| cryptography / cffi / pycparser and other worker dependencies | Adjacent distribution metadata | Preserve package and transitive license texts in binary distributions |
| Windows SDK packaging tools | Build-machine tools only | Not redistributed; inbox Windows APIs replace the former installed SignTool dependency. See [Microsoft SDK REDIST list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) |
| Inno Setup | [Official license](https://jrsoftware.org/inno-setup) | Jordan Russell and Martijn Laan; retain installer-runtime attribution |


## External TAP inputs

The offline TAP build recipe references TAP-Windows6 9.27.0 under GPL-2.0 with the WDK exception, Microsoft/OpenVPN DevCon at f4caadeffb5b14b50ae37de5c9c06d72ead6a149 under MS-PL, OpenVPN v2.6.10 tapctl under GPL-2.0, NSIS 3.13 and ShellLink. Their notices are preserved under docs/licenses. The source release includes neither the original driver package nor the derived offline installer.

## Default audio

The original CC0 Arrival.wav is the default startup sound. The CC0 generator and notices accompany the source. Custom audio remains local.

haruudu's [A polished, modern futuristic logo sound intro for a tech startup](https://pixabay.com/sound-effects/film-special-effects-a-polished-modern-futuristic-logo-sound-intro-for-a-tech-startup-535508/) is the specified DEFAULT completion sound, Sounds/Completion.mp3, under the [Pixabay Content License](https://pixabay.com/service/terms/). It is incorporated into the application experience, not relicensed as GPL/CC0 or offered as an independent sound download. Original CC0 fallback WAVs retain their own license. See app/assets/sounds/requested/NOTICE.md for hashes and durations.

## Spectral references and acknowledgements

Spectral.hlsl retains attribution to Kai Cryan's MIT omarchy-edge-glow. Design references include ADsurfboard/aurora-siri and AkashKundu03/SwiftUI-BreathingScreen under their original MIT notices. See docs/licenses and docs/upstream/CREDITS.md. OpenJPEG remains BSD-2-Clause and is used only for notification-icon decoding, not to alter file-transfer protocols.

The [source availability statement](SOURCE-AVAILABILITY.md) and [distribution guide](docs/DISTRIBUTION.md) describe what the release contains. KcpSharp and YamlDotNet are MIT-licensed external NuGet dependencies. See [KcpSharp](docs/licenses/KcpSharp-MIT.txt), [YamlDotNet](docs/licenses/YamlDotNet-MIT.txt) and [libyaml](docs/licenses/libyaml-MIT.txt). Windows SDK and build tools are external inputs.
