# Third-party notices

The root GPL v2 license is preserved from nekodrop v2.6.0. Application headers identify GPL-2.0-only; separately licensed files and processes retain their own terms.

| Component | Version or source | License and role |
| --- | --- | --- |
| nekodrop | [v2.6.0](https://github.com/zheznanohana/nekodrop/tree/v2.6.0), 75c64213dfc6d1b60c3aab1081fe229a6b25a6fa | GPL-2.0-only source headers; communication/service/application foundation |
| winawdl | [0db7031589dc2bca03c0893db341176376962047](https://github.com/raph559/winawdl/tree/0db7031589dc2bca03c0893db341176376962047) | MIT / GPL-2.0; separate GPL-3.0 AWDL portions |
| ForbiddenItlwm | [96ff71e0211789239f6fbf6b64ac8e7fd22b41aa](https://github.com/retropineaple/ForbiddenItlwm/tree/96ff71e0211789239f6fbf6b64ac8e7fd22b41aa) | GPL-2.0; Intel firmware has separate redistribution terms |
| devourer | [5392cec53545c352c12bdf42880c4941c844d592](https://github.com/xiaoyueRX/devourer/tree/5392cec53545c352c12bdf42880c4941c844d592) | GPL-2.0; RTL8852 backend |
| OWL / awdld | [da255a70f221784c836d943dd3f243bc798f223b](https://github.com/seemoo-lab/owl/tree/da255a70f221784c836d943dd3f243bc798f223b) | Separate GPL-3.0-or-later AWDL daemon |
| WirDrop | [7c5308ca7fb9ee3d375e4c4ca93f7f9d6a7542a6](https://github.com/JungyoKim/WirDrop/tree/7c5308ca7fb9ee3d375e4c4ca93f7f9d6a7542a6) | MIT; Apple ID helpers and identity format references |
| quickshare-cli-py | [891c73b88720587470cec602bfe5a9cc321ef25a](https://github.com/adityatelange/quickshare-cli-py/tree/891c73b88720587470cec602bfe5a9cc321ef25a) | MIT; separate optional Quick Share worker |
| anDrop | [e16323d9adfc14af0683b5e8f602a14760516e45](https://github.com/TakeruF/androp/tree/e16323d9adfc14af0683b5e8f602a14760516e45) | GPL-3.0-only; separate optional Huawei worker |
| mt76 and connac3 | Notices in mtradio/LICENSE.mt76 and mtkradio/third_party/connac3/LICENSE | BSD-3-Clause / BSD-3-Clause-Clear |
| Firmware | Exact downloads and hashes in scripts/fetch-deps.ps1 | Intel, MediaTek and Realtek redistribution terms; not covered by the root license |
| Wintun | [Official prebuilt license](https://www.wintun.net/) | Unmodified supported DLL under its specific binary license, distinct from GPL source |
| TAP-Windows6 | [OpenVPN source](https://github.com/OpenVPN/tap-windows6) | GPL-2.0; exact reused installer/source mapping remains a release gate |
| CoreJ2K / CoreJ2K.Windows | NuGet 2.4.2.112 | BSD-3-Clause; retain package notices and image-codec attribution |
| .NET / WindowsDesktop / Microsoft.Extensions / CsWinRT | Project/NuGet metadata | Microsoft project licenses, including MIT and SDK-specific grants |
| Python | CPython 3.12.8 | PSF license and original notices |
| cryptography / cffi / pycparser and other worker dependencies | Adjacent distribution metadata | Preserve package and transitive license texts in binary distributions |
| Windows SDK packaging tools | [Microsoft SDK REDIST list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) | SDK terms and MSIX packaging-purpose restrictions; catalog-signing use requires confirmation |
| Inno Setup | [Official license](https://jrsoftware.org/inno-setup) | Jordan Russell and Martijn Laan; retain installer-runtime attribution |

## Spectral references

Spectral.hlsl retains its original attribution. The implementation ports palette, distance-field, rim/band/haze and reveal concepts from Kai Cryan's MIT-licensed [omarchy-edge-glow](https://github.com/KaiCryan/omarchy-edge-glow/tree/e8580b6d917fde2cfe073eda78c8c31c3b065680). Activation design also studied MIT-licensed [aurora-siri](https://github.com/ADsurfboard/aurora-siri/tree/c52c06aec629b92a2449423f64753e91bf524b07) and [SwiftUI-BreathingScreen](https://github.com/AkashKundu03/SwiftUI-BreathingScreen/tree/909d95afc489f2a3102bb61d02a01257147efd8b). Full notices are in docs/licenses and the original docs/aurora/phase03/licenses attribution path.

No Apple proprietary shader, Apple product logo, demonstration sound or system font file is distributed as an AuroraDrop-authored asset. Existing application branding is retained. Maintainer-provided screenshots are reproduced unchanged with explicit permission. Trademarks remain with their owners and imply no endorsement.

This source publication does not assert that every reused binary is cleared for redistribution. See [source availability](SOURCE-AVAILABILITY.md). Original copyright notices, SPDX headers and [upstream contributor credits](docs/upstream/CREDITS.md) remain authoritative for their components.
