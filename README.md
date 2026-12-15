# AuroraDrop

Share files with nearby devices from Windows. Pick a device on the radar, drop files onto it and follow the transfer from the same window. AuroraDrop builds on [NekoDrop](https://github.com/zheznanohana/nekodrop) and adds a Windows desktop interface with native GPU effects and sound.

[v1.1.0 release](https://github.com/waves1106/AuroraDrop/releases/tag/v1.1.0) · [Download source](https://github.com/waves1106/AuroraDrop/releases/download/v1.1.0/AuroraDrop-v1.1.0-Source.zip) · [SHA-256](https://github.com/waves1106/AuroraDrop/releases/download/v1.1.0/SHA256SUMS.txt) · [Installation safety](docs/INSTALLATION.md) · [Hardware](docs/HARDWARE.md) · [Known limitations](docs/KNOWN-ISSUES.md)

## Aurora Glass in v1.1.0

**Official source release.** v1.1.0 has no Windows Setup, runtime ZIP or automatic upgrade. The service and wireless driver require further validation on Windows. [Build the desktop projects](docs/BUILDING.md) or read the [release notes](docs/RELEASE-NOTES.md).

![Nearby in dark mode with three sample devices around This PC](docs/assets/glass02-nearby.png)

Nearby, Transfers, History, Plugins and Settings share a left navigation rail. Switch between radar, list and grid views, add files with the Windows picker or paste a selection. The sending orb, receive prompt, live transfer rate and completion effect keep progress visible.

![Appearance in light mode with system, light and dark choices and accent controls](docs/assets/glass02-appearance.png)

Choose English or Chinese, follow the system theme or set a light or dark appearance. Adjust accent colour, navigation opacity, sounds and motion in Settings. Both images are WPF captures with simulated data.

## Requirements and compatibility

The desktop projects target .NET 8 on Windows x64, starting at Windows 10 build 19041. Nearby Apple device discovery depends on compatible wireless hardware, firmware and driver support. Check the [hardware guide](docs/HARDWARE.md) for the limits of a local build.

Version 1.1.0 integrates [NekoDrop v2.9.0](https://github.com/zheznanohana/nekodrop/tree/v2.9.0), protocol workers and plugin permissions. Available protocols depend on the active modules and device configuration. See the [changelog](CHANGELOG.md), [build notes](docs/BUILDING.md), [troubleshooting guide](docs/TROUBLESHOOTING.md) and [security policy](SECURITY.md).

Xiaomi Share, Lyra, Windows Apple ID sign-in and renewal are excluded. Existing identities and Mac imports remain available. See the [distribution guide](docs/DISTRIBUTION.md) for the source layout and component terms.

## License and acknowledgements

AuroraDrop retains the [GPL-2.0-only license](LICENSE) and upstream copyright notices. Separate terms apply to bundled workers, firmware, libraries and sounds. See [third-party notices](THIRD-PARTY-NOTICES.md) and [source availability](SOURCE-AVAILABILITY.md).

Thanks to NekoDrop's original author [@zheznanohana](https://github.com/zheznanohana) and all [upstream contributors](docs/upstream/CREDITS.md) for the communication, AWDL, driver and installation foundation. Spectral work also credits [Kai Cryan](https://github.com/KaiCryan/omarchy-edge-glow), [ADsurfboard](https://github.com/ADsurfboard/aurora-siri) and [Akash Kundu](https://github.com/AkashKundu03/SwiftUI-BreathingScreen), with their original notices retained.
