# AuroraDrop v1.0.1 — Aurora Symphony

The first official public binary release of AuroraDrop. Final manual real-device acceptance has passed, including installation, bidirectional transfers, concurrent Wi-Fi, notification previews and the accepted audiovisual interactions.

AuroraDrop builds on [nekodrop](https://github.com/zheznanohana/nekodrop) v2.6.0. Thanks to original author [@zheznanohana](https://github.com/zheznanohana) and all upstream contributors. The original GPL v2 license and author acknowledgements are preserved.

## Downloads

- **AuroraDrop-v1.0.1-Setup-x64.exe** — Windows x64 installer.
- **Start-AuroraDrop-Setup.ps1** — required setup launcher; elevates before selecting a protected temporary root and retains logs. Keep it beside Setup. Direct Setup launch without that root is rejected.
- **AuroraDrop-v1.0.1-x64.zip** — full installed-runtime payload; not portable.
- **AuroraDrop-v1.0.1-Source.zip** — exact application source, fixed modified dependency snapshots, patches, build scripts, static libusb source/recipe, OpenJPEG source and original notices.
- **SHA256SUMS.txt** — SHA-256 values for the four files above.

Install official TAP-Windows with Utilities independently before installation. An existing working supported dependency should be left unchanged. AuroraDrop does not redistribute or download the TAP installer. OpenJPEG 2.5.4 replaces CoreJ2K/JJ2000 for JPEG 2000 notification icons. SDK signing tools and personal demonstration audio are not bundled.

## Validation and source

Release tag **v1.0.1** identifies the accepted source commit **e14f2988edb55e72c2814182bed72650a6ca4c91**, matching the source bundle and BUILD-PROVENANCE.json. These are the previously audited and manually accepted artifacts; they were not rebuilt for publication. [CI passed](https://github.com/waves1106/AuroraDrop/actions/runs/47266839101). Targeted checks cover 13 JP2 decoder cases, seven actual-client previews, native/WOW64 prerequisite lookup, archive integrity and every payload-file hash. The 672 protected runtime files and frozen renderer, signer and shaders match the accepted baseline.

The communication stack, concurrent Wi-Fi mechanism, GPU Shader, audiovisual interactions, defaults and user settings are unchanged. Installation preserves shared-service ownership guards, backups and rollback. Setup is unsigned; SmartScreen may display a prompt. Back up the accepted installation/settings before an intentional upgrade and do not run an old uninstaller while the new version owns shared service, certificate, driver and Shell identities.

See [installation](https://github.com/waves1106/AuroraDrop/blob/main/docs/INSTALLATION.md), [recovery](https://github.com/waves1106/AuroraDrop/blob/main/docs/RECOVERY.md), [source availability](https://github.com/waves1106/AuroraDrop/blob/main/SOURCE-AVAILABILITY.md) and [third-party notices](https://github.com/waves1106/AuroraDrop/blob/main/THIRD-PARTY-NOTICES.md).

Anonymous downloads and SHA-256 checks passed for all five published assets. This release is marked Latest.
