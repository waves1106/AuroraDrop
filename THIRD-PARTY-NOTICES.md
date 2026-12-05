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
| TAP-Windows6 | Separately installed official dependency; accepted version 9.24.7.601 | Not redistributed by AuroraDrop; obtain binary, source and terms from OpenVPN |
| libusb (static RTL dependency) | 1.0.30; source archive SHA-512 3251c9f41e900efa13caf981483f46886c8434bf4c30f3fd3073921b06be9977cebcf4a18f7bc46db86e33d7f19752296377be9050abfb8d887ffeb377864647 | LGPL-2.1-or-later; full source and vcpkg recipe required for rebuilding/relinking the GPL RTL executable |
| radiotap-library | 94984dd829a605a2d7af55241145c159607f3b30 | ISC; copyright/permission text included under docs/licenses/runtime |
| OpenJPEG | 2.5.4; source ZIP SHA-256 1048d084b89ac1587e3b0dca00b863a757fed2bc1804c6355eb4bce9090356b7 | BSD-2-Clause; source-built JP2 icon decoder; original license in docs/licenses/runtime/OpenJPEG-2.5.4.txt. CoreJ2K is no longer shipped. |
| .NET / WindowsDesktop / Microsoft.Extensions / CsWinRT | Project/NuGet metadata | Microsoft project licenses, including MIT and SDK-specific grants |
| Python | CPython 3.12.8 | PSF license and original notices |
| cryptography / cffi / pycparser and other worker dependencies | Adjacent distribution metadata | Preserve package and transitive license texts in binary distributions |
| Windows SDK packaging tools | Build-machine tools only in v1.0.1 | Not redistributed; inbox Windows APIs replace the former installed SignTool dependency. See [Microsoft SDK REDIST list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) |
| Inno Setup | [Official license](https://jrsoftware.org/inno-setup) | Jordan Russell and Martijn Laan; retain installer-runtime attribution |

## Spectral references

Spectral.hlsl retains its original attribution. The implementation ports palette, distance-field, rim/band/haze and reveal concepts from Kai Cryan's MIT-licensed [omarchy-edge-glow](https://github.com/KaiCryan/omarchy-edge-glow/tree/e8580b6d917fde2cfe073eda78c8c31c3b065680). Activation design also studied MIT-licensed [aurora-siri](https://github.com/ADsurfboard/aurora-siri/tree/c52c06aec629b92a2449423f64753e91bf524b07) and [SwiftUI-BreathingScreen](https://github.com/AkashKundu03/SwiftUI-BreathingScreen/tree/909d95afc489f2a3102bb61d02a01257147efd8b). Full notices are in docs/licenses and the original docs/aurora/phase03/licenses attribution path.

No Apple proprietary shader, Apple product logo, demonstration sound or system font file is distributed as an AuroraDrop-authored asset. Existing application branding is retained. Maintainer-provided screenshots are reproduced unchanged with explicit permission. Trademarks remain with their owners and imply no endorsement.

This source publication does not assert that every reused binary is cleared for redistribution. See [source availability](SOURCE-AVAILABILITY.md). Original copyright notices, SPDX headers and [upstream contributor credits](docs/upstream/CREDITS.md) remain authoritative for their components.

The v1.0.1 release carries original .NET 8.0.34, WindowsDesktop, System.Drawing.Common, OpenJPEG, libusb and radiotap notices. The Python embed license and distribution-specific metadata/licenses remain beside their runtime files. The 279 fixed Cargo.lock archives and 517 original notices, plus supplementary notices at recorded VCS pins, are retained from Phase 07.1. Historical CoreJ2K/TAP audit notices stay in the source history and are excluded from the binary payload.

# Local offline TAP development candidate

This addendum applies only to `1.0.2-rc.3.offline1`, not historical releases. OpenVPN TAP-Windows6 9.27.0 (GPL-2.0 with its documented WDK system-library exception) supplies the unmodified Microsoft-signed driver. The installer derives from OpenVPN's GPL-2.0 NSIS script and is clearly marked as modified. DevCon is source-built from OpenVPN's Microsoft Windows-driver-samples fork commit `f4caadeffb5b14b50ae37de5c9c06d72ead6a149` under MS-PL. tapctl is source-built from OpenVPN v2.6.10 under GPL-2.0. NSIS 3.13 retains its zlib, bzip2 and CPL-1.0 notices and full corresponding sources; this installer uses LZMA. ShellLink's archived source/binary match is recorded but that plugin is not embedded or called by the modified installer. Original source, generated configuration, build scripts and license texts accompany the local candidate. See [audit](docs/offline-tap/AUDIT.md). Redistribution is not declared cleared merely because upstream distributed a binary.
