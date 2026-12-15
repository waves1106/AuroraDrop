# AuroraDrop v1.1.0 — Aurora Glass

*A new architecture. A refined experience.*

**This is the official v1.1.0 source release.** It contains the Windows application source, native rendering code, service and driver sources, build instructions and tests. There is no Windows installer, runtime ZIP or in-place update for this version.

## Aurora Glass

Nearby devices take center stage. Switch from radar to list or grid view, drop files on a device, or add them with the Windows file picker. The new left navigation keeps transfers, recent activity, plugins and settings within reach.

The desktop interface offers system, light and dark appearance settings, adjustable motion and sound, and an opaque navigation option. Native GPU spectrum effects, the sending orb, incoming requests, live throughput and completion feedback remain part of the experience.

## Architecture and security

- Integrates the NekoDrop v2.9.0 foundation, protocol hosting and plugin permission controls.
- Checks service identity, ownership, protected paths and installation records before migration. The recovery journal verifies backups before restoring application files.
- Excludes the Windows Apple ID sign-in and renewal helpers. Anonymous AirDrop and existing local identity imports remain in the source. Contacts Only rejects requests when the local identity is missing.
- Defers Xiaomi Share, including Lyra discovery, QR pairing and account login. Their implementations and associated DNS and logging dependencies are outside this release.

## Windows installation and upgrades

**Do not install an engineering build or copy these files over a working installation.** The privileged service, wireless proxy driver and Explorer integration require separate deployment and trust validation. The installation entry points are disabled in this source release. There is no commercial publisher signature for the engineering application or Setup. Existing third-party signatures do not sign AuroraDrop.

If ordinary users can modify an existing LocalSystem service directory or its dependencies, have an administrator secure the installation before using it. Closing the desktop client can leave the service running. See [installation safety](https://github.com/waves1106/AuroraDrop/blob/v1.1.0/docs/INSTALLATION.md).

## Verification and limitations

Offline tests cover protocol routing, transfer lists, relay, module selection, update filtering and installation recovery fixtures. English and Chinese WPF checks use simulated devices. Live phone transfers, driver trust, full system rollback and prolonged resource use have not been verified on the final source revision. Hardware support depends on the adapter and firmware.

## Downloads

- [AuroraDrop-v1.1.0-Source.zip](https://github.com/waves1106/AuroraDrop/releases/download/v1.1.0/AuroraDrop-v1.1.0-Source.zip) contains the project sources and build materials.
- [SHA256SUMS.txt](https://github.com/waves1106/AuroraDrop/releases/download/v1.1.0/SHA256SUMS.txt) verifies the named source archive. GitHub also generates its own source snapshots.

[Build the desktop projects](https://github.com/waves1106/AuroraDrop/blob/v1.1.0/docs/BUILDING.md) · [Known limitations](https://github.com/waves1106/AuroraDrop/blob/v1.1.0/docs/KNOWN-ISSUES.md) · [Third-party notices](https://github.com/waves1106/AuroraDrop/blob/v1.1.0/THIRD-PARTY-NOTICES.md)

## Acknowledgements

Thank you to [zheznanohana](https://github.com/zheznanohana), the [NekoDrop project](https://github.com/zheznanohana/nekodrop) and its contributors for the communication and Windows integration work. Thanks to Kai Cryan, ADsurfboard, Akash Kundu and the maintainers of the protocol, driver and multimedia projects. Original copyright notices and component licenses remain in effect.
