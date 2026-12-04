<p align="center"><img src="app/assets/auroradrop.png" width="96" alt="AuroraDrop"></p>
<h1 align="center">AuroraDrop</h1>
<p align="center"><strong>Beyond File Sharing.</strong></p>
<p align="center">Windows · AirDrop · GPU-powered spectral interactions</p>
<p align="center"><a href="https://github.com/waves1106/AuroraDrop/releases">Releases</a> · <a href="docs/INSTALLATION.md">Installation</a> · <a href="docs/HARDWARE.md">Hardware</a> · <a href="docs/BUILDING.md">Build from source</a></p>

AuroraDrop is a Windows file-sharing application built on [nekodrop](https://github.com/zheznanohana/nekodrop) v2.6.0, combining native AirDrop compatibility with a GPU-powered audiovisual experience. The upstream project provides the communication, AWDL and driver support; AuroraDrop adds spectral desktop interactions and customization.

**Release status:** [v1.0.1 — Aurora Symphony](https://github.com/waves1106/AuroraDrop/releases/tag/v1.0.1) is the first official public binary release and the Latest Release. Final manual real-device acceptance has passed. Install official TAP-Windows with Utilities independently; concurrent Wi-Fi is retained. See [installation](docs/INSTALLATION.md) and [source availability](SOURCE-AVAILABILITY.md).

**Development status:** v1.0.2 remains **NO-GO**, with local candidates only. Development is based on NekoDrop v2.6.0 with selected stability fixes through v2.6.6; this is not a complete baseline upgrade. See the [stability gate](docs/harmony-rc3/GATE.zh-CN.md) for remaining installation, resource and real-device acceptance requirements. The v1.0.1 release assets and tag are unchanged.

## Downloads

- [Windows x64 installer](https://github.com/waves1106/AuroraDrop/releases/download/v1.0.1/AuroraDrop-v1.0.1-Setup-x64.exe) and [required setup launcher](https://github.com/waves1106/AuroraDrop/releases/download/v1.0.1/Start-AuroraDrop-Setup.ps1).
- [Full runtime ZIP](https://github.com/waves1106/AuroraDrop/releases/download/v1.0.1/AuroraDrop-v1.0.1-x64.zip) (not portable).
- [Complete corresponding source and patches](https://github.com/waves1106/AuroraDrop/releases/download/v1.0.1/AuroraDrop-v1.0.1-Source.zip).
- [SHA-256 checksums](https://github.com/waves1106/AuroraDrop/releases/download/v1.0.1/SHA256SUMS.txt).

Keep the launcher beside Setup and follow the [installation guide](docs/INSTALLATION.md). Existing working TAP dependencies should be left unchanged. No personal demonstration audio or SDK signing tools are bundled.

## Screenshots

Actual application screenshots, provided by the maintainer and reproduced unchanged. They show a localized Windows interface; captions and public documentation are in English. No demonstration video or audio is included.

### Incoming AirDrop request

<img src="docs/assets/incoming-airdrop.png" width="1000" alt="Incoming AirDrop request with spectral screen-edge lighting">

<table><tr><td width="64%" valign="top"><h3>Interactive sending orb</h3><img src="docs/assets/sending-orb.png" width="720" alt="Centered interactive sending orb"></td><td width="36%" valign="top"><h3>Visual customization</h3><img src="docs/assets/visual-settings.png" width="420" alt="Native WPF visual customization settings"></td></tr></table>

## Features

- **Native AirDrop compatibility:** bidirectional transfers with compatible Apple devices through their AirDrop interface, with no additional iPhone app. Discovery and transfer support come from nekodrop.
- **Spectral desktop feedback:** Direct3D 11, HLSL and DirectComposition screen-edge lighting, flowing color, activation and dismissal transitions.
- **Interactive sending orb:** global shortcut, file and device selection, and one outward spectral wave when the orb appears. It remains available for file selection after the wave ends.
- **Audiovisual feedback:** configurable arrival audio, shared send/receive completion audio and a default three-stage completion wave. Success feedback follows real engine terminal states, not a full progress bar.
- **Personalization:** visual presets, glow and motion parameters, custom completion timing, visual configuration import/export and native shortcut recording.
- **Windows integration:** the upstream tray interface, File Explorer integration, background transfers and concurrent Wi-Fi on supported hardware/configurations.

Custom audio files can be imported through the UI settings. Some demonstration sounds are not included in the public release due to redistribution restrictions. Without imported audio, visual feedback still works. AuroraDrop is an independent open-source project and is not affiliated with Apple Inc.; its visual inspiration is not an Apple Intelligence feature.

## Requirements and compatibility

Windows x64, version 10 build 19041 or later, and supported wireless hardware are required by the current installer. The maintainer reports successful Windows 11 / MediaTek MT7922 / iPhone bidirectional transfers, concurrent Wi-Fi and v1.0.1 real-device and audiovisual acceptance. Other hardware support is inherited from upstream and has not been revalidated by AuroraDrop. [Read the compatibility matrix](docs/HARDWARE.md).

## Installation and recovery

Read the [installation guide](docs/INSTALLATION.md) and [uninstallation/recovery guide](docs/RECOVERY.md) before using an installer. Installation requires administrator rights and can change drivers, networking, certificates and a shared Windows service; temporary network interruption is possible.

Existing nekodrop users must follow a controlled migration. The two products share service, driver, certificate and Shell identities and should not be treated as independent installations. A full runtime ZIP is **not portable** and does not configure those dependencies.

The installer is currently unsigned. Windows SmartScreen may display a warning.

## Getting started

Once a supported installation is complete, use the tray interface to configure receiving and discover devices. Open the sending orb with its configured shortcut, choose files, then choose the destination. Accept or decline incoming requests from the request panel. Hiding the visual interface does not cancel a transfer.

## Customization

Open **Settings → UI** for spectral rendering, entrance/dismissal, sending-orb activation, completion waves, audio and shortcut controls. Changes use a draft until Save; Cancel discards them. [Customization guide](docs/CUSTOMIZATION.md).

## Architecture and building

The native WPF client and spectral renderer sit above the unchanged upstream communication service, radio backends and separate protocol workers. [Architecture](docs/ARCHITECTURE.md) · [Build instructions](docs/BUILDING.md) · [Contributing](CONTRIBUTING.md).

## Known limitations

- Hardware support and concurrent Wi-Fi depend on the card, firmware and network configuration; this is not universal Windows AirDrop support.
- No personal or third-party demonstration sounds are bundled. Audio import and software playback synchronization remain available.
- Automatic updates to upstream nekodrop installers are blocked for derivative builds. Use reviewed manual upgrades.
- Software timing measurements do not establish physical speaker-to-display latency.
- Release dependencies retain their separate licenses and reviewed source/redistribution scope. See [source availability](SOURCE-AVAILABILITY.md).

For problems, read [troubleshooting](docs/TROUBLESHOOTING.md). Do not post account credentials, Wi-Fi secrets, private certificates or unredacted logs. [Security policy](SECURITY.md).

## License

AuroraDrop-authored derivative application code follows **GPL-2.0-only**, as identified in source headers. The upstream GPL v2 text is preserved in [LICENSE](LICENSE). Components have their own licenses, including MIT, BSD and separate GPL-3.0 workers; the repository is not a blanket relicensing of those components. See [third-party notices](THIRD-PARTY-NOTICES.md) and [source availability](SOURCE-AVAILABILITY.md).

## Acknowledgements

AuroraDrop is built upon the open-source project [nekodrop](https://github.com/zheznanohana/nekodrop). Special thanks to its original author [@zheznanohana](https://github.com/zheznanohana) and all contributors for providing the underlying communication and driver support.

Building on this foundation, AuroraDrop focuses on GPU-powered spectral animations, immersive audiovisual interactions, and a personalized user experience, while respecting and complying with the original project's open-source license.

The spectral implementation also credits [Kai Cryan's omarchy-edge-glow](https://github.com/KaiCryan/omarchy-edge-glow), [ADsurfboard's aurora-siri](https://github.com/ADsurfboard/aurora-siri) and [Akash Kundu's SwiftUI-BreathingScreen](https://github.com/AkashKundu03/SwiftUI-BreathingScreen). Their MIT notices are retained in `docs/licenses`. See the [upstream contributor credits](docs/upstream/CREDITS.md) for the communication stack's authors and dependencies.
