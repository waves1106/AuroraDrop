<p align="center"><img src="app/assets/auroradrop.png" width="96" alt="AuroraDrop"></p>
<h1 align="center">AuroraDrop</h1>
<p align="center"><strong>v1.0.2 — Aurora Harmony</strong></p>

AuroraDrop is a UI and immersive audiovisual experience enhancement built upon [NekoDrop](https://github.com/zheznanohana/nekodrop).

The communication stack is based on NekoDrop v2.6.0 with selected fixes through v2.6.6. This is not a complete v2.6.6 baseline upgrade. AuroraDrop focuses on GPU spectral rendering, desktop lighting, the sending orb, native file selection, immersive sound/visual feedback and personalization.

**Stable release:** [AuroraDrop v1.0.2 — Aurora Harmony](https://github.com/waves1106/AuroraDrop/releases/tag/v1.0.2). The developer reports [37/37 manual checks passed](docs/release-v1.0.2/DEVELOPER-MANUAL-ACCEPTANCE.md). The public build uses an original CC0 arrival sound and the specified haruudu completion sound. The HomePod recording is excluded from public code and artifacts. The complete local edition is preserved separately.

## Installation

The complete Windows x64 Setup includes TAP 9.27.0 and Utilities for offline installation. Double-click Setup and approve the Windows administrator prompt. No OpenVPN website visit, dependency download or PowerShell command is required. Shared TAP repair and NekoDrop migration require explicit consent; newer compatible drivers are not silently downgraded. [Installation guide](docs/INSTALLATION.md).

The runtime ZIP is the complete payload, not a portable installation. Services, drivers and Shell integration require Setup. The matching source ZIP and SHA256SUMS accompany the release. [Source availability](SOURCE-AVAILABILITY.md).

## Experience

- GPU-powered spectral animation and desktop-wide send/receive feedback.
- A clickable sending orb and native Windows multi-file selection.
- Bounded window/swap-chain reuse and controlled visual-engine recovery.
- An original CC0 default arrival sound in this public edition and haruudu default completion. Custom audio import and mute remain available. The maintainer-authorized public substitution does not distribute the HomePod recording.
- Chinese/English interfaces, light/dark themes and personal visual settings.
- Upstream communication, wireless modes and selected mDNS recovery fixes.

## Screenshots

<img src="docs/assets/incoming-airdrop.png" width="1000" alt="Incoming AirDrop request with spectral lighting">
<img src="docs/assets/sending-orb.png" width="720" alt="Interactive sending orb">
<img src="docs/assets/visual-settings.png" width="420" alt="Visual settings">

## Documentation

[Release notes](docs/RELEASE-NOTES.md) · [Known issues](docs/KNOWN-ISSUES.md) · [Building](docs/BUILDING.md) · [Recovery](docs/RECOVERY.md) · [Third-party notices](THIRD-PARTY-NOTICES.md).

Normal reuse remained bounded in the recorded component tests; forced GPU recreation and NVIDIA capture-module behavior retain their documented limits. Hardware coverage is specific to tested adapters. Automatic installation of upstream NekoDrop releases is disabled to protect this derivative. Use reviewed AuroraDrop upgrades.

## License and acknowledgements

AuroraDrop derivative application code retains GPL-2.0-only and the original [GPL text](LICENSE). Separate components and audio retain their own terms; they are not blanket-relicensed as GPL or CC0.

Thanks to NekoDrop's original author [@zheznanohana](https://github.com/zheznanohana) and all [upstream contributors](docs/upstream/CREDITS.md) for the communication, AWDL, driver and installation foundation. Spectral work also credits [Kai Cryan](https://github.com/KaiCryan/omarchy-edge-glow), [ADsurfboard](https://github.com/ADsurfboard/aurora-siri) and [Akash Kundu](https://github.com/AkashKundu03/SwiftUI-BreathingScreen), with their original notices retained.
