# AuroraDrop v1.0.2 — Aurora Harmony

AuroraDrop is a UI and immersive audiovisual experience enhancement built upon NekoDrop.

## Highlights

- **All-in-one offline installer:** a single Windows x64 EXE with built-in TAP-Windows 9.27.0 and Utilities. Automatic dependency installation requires no dependency website visit or PowerShell command.
- **Improved floating orb interactions:** native multi-file selection, correct foreground ownership and protection against repeated dialog entry.
- **Enhanced audiovisual experience:** preserve GPU spectral animation, send/receive feedback, customization, mute and sound/visual synchronization.
- **Improved GPU resource management:** bounded window/swap-chain reuse and controlled recovery without permanently disabling the user's animation preference.
- **Enhanced AirDrop discovery reliability:** selected upstream mDNS recovery and discovery diagnostics.
- **Safer installation and migration:** NekoDrop shared-service migration, ownership tracking and protection against silently downgrading shared TAP drivers.
- **Selected upstream NekoDrop v2.6.6 improvements:** this distribution remains based on v2.6.0 with selected fixes through v2.6.6, not a complete baseline upgrade.

## Public audio edition

With the maintainer's explicit authorization, this public release uses the existing original **CC0 arrival sound** as a temporary replacement for the requested HomePod recording. The HomePod recording is not distributed. **haruudu remains the default completion sound**, with its Pixabay license/source notice. Custom audio import and mute remain available. The complete local edition is preserved separately.

## Validation and known limitations

Developer Manual Acceptance reports **37/37 PASS**: installation/upgrade 7, UI/audiovisual 10, real transfers 9, stability 6, clean VM 5. This is a developer declaration, not generated test output. Original manual timestamps/build hashes and VM logs have not been independently corroborated. Automated and component long-run evidence is kept separate. Only the authorized public audio/packaging changes receive targeted smoke checks; prior unaffected tests are retained.

Normal render reuse remained bounded in recorded tests. NVIDIA capture-module handle growth on repeated forced device/swap-chain creation remains a known compatibility issue. Hardware support is adapter-specific; experimental Intel/Realtek paths are not universal guarantees. Some newer upstream URL/drag/theme and LocalSend response-address/cancellation behavior is not fully incorporated. Upstream NekoDrop automatic installers cannot overwrite this derivative. Setup is unsigned; Windows may show a SmartScreen prompt.

## Assets

- AuroraDrop-v1.0.2-Setup-x64.exe
- AuroraDrop-v1.0.2-x64.zip — complete installed runtime, not portable
- AuroraDrop-v1.0.2-Source.zip — complete corresponding public source and dependencies
- SHA256SUMS.txt

Thanks to [@zheznanohana](https://github.com/zheznanohana) and all [NekoDrop contributors](https://github.com/zheznanohana/nekodrop). The original GPL text, copyright, third-party licenses, corresponding source and modification records are retained. No blanket GPL/CC0 relicensing of third-party audio is asserted. v1.0.1 remains unchanged.
