# AuroraDrop 1.0.1 candidate — Binary release closure (unreleased)

This candidate changes installer signing and release evidence only. It does not upgrade the running installation. The public v1.0.0 source tag is unchanged; changed sources will use a new version when cleared.

- Removed redistribution of SDK SignTool and its companion packaging/signing DLL group.
- Added a source-built native helper using System32 Windows signing APIs, with DLL/CAT/MSIX cryptographic verification, catalog-member checks and installer preflight.
- Retained nonexportable per-machine installation keys, service ownership checks, backups and rollback behavior.
- Added isolated signing/tamper tests, Windows PowerShell 5.1 STA interoperability coverage, fixed-revision source/patch exports and additional original notices.

**Not a stable binary release.** TAP installer source correspondence and CoreJ2K/JJ2000 license clarification remain open. See [audit](BINARY-RELEASE-AUDIT.md). Local archive integrity and regression success do not close legal gates. No binaries or personal audio are uploaded while these remain unresolved.

# AuroraDrop v1.0.0 — Aurora Symphony (source snapshot)

AuroraDrop v1.0.0 prepares the first public source release of AuroraDrop, a Windows file-sharing application built on nekodrop that combines native AirDrop compatibility with GPU-powered spectral animations and audiovisual interactions.

## Highlights

Native bidirectional AirDrop support from nekodrop; spectral screen-edge lighting; interactive sending orb with single-wave activation; three-stage completion feedback; configurable audio synchronization; visual presets and timing controls; native shortcut recording; upstream Windows File Explorer integration.

## Downloads

The source tree is public. The x64 installer, full runtime ZIP and corresponding-source materials remain withheld until the binary audit gates are closed. The release remains a draft; it is not a stable binary download announcement. A payload ZIP is not portable.

## Requirements and installation notes

See [hardware](HARDWARE.md), [installation](INSTALLATION.md) and [recovery](RECOVERY.md). Administrator approval, driver changes and temporary network interruption are possible. Existing nekodrop users must account for shared service, certificate, driver and Shell identities.

## Known limitations

No demonstration sounds are bundled. Hardware support is not universal. The installer is currently unsigned. Windows SmartScreen may display a warning. No new installation or phone test was performed during release preparation; RC.3 device acceptance was reported by the maintainer.

## Acknowledgements

Thanks to [nekodrop](https://github.com/zheznanohana/nekodrop), its original author [@zheznanohana](https://github.com/zheznanohana) and all contributors for the communication and driver stack. See [third-party notices](../THIRD-PARTY-NOTICES.md).
