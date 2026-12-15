# Windows installation and upgrades

**v1.1.0 is available as source only.** The release contains no Setup, runtime ZIP, signed driver package or MSIX. Downloading the source does not upgrade an existing installation. Never overlay a working installation with a local build or accept machine-wide certificate trust to try this release.

The Windows service runs as LocalSystem. If ordinary users can modify the installation directory or its dependencies, stop using the installation and contact a trusted administrator. Close active transfers, prepare an alternative network connection and preserve a recovery image. An administrator can check the service name, executable path, status and startup mode in Windows Services. For a confirmed unsafe installation, disable automatic startup and stop NekoDropService. Wireless sharing and network connectivity can be interrupted. Avoid maintenance scripts in a writable installation. Keep Windows security protections enabled.

## Installer sources

The default location is under Program Files. The source checks for unsafe permissions, unrecognized service binaries, mismatched records, directory links and incomplete transactions. A verified previous installation with a retired helper or missing service may require a separate protected directory and explicit migration approval. Never fabricate completion records, overwrite an unknown service or remove shared drivers to force an upgrade.

Offline fixtures cover file restoration and refusal cases. No public upgrade path is certified for v1.1.0. Read [known limitations](KNOWN-ISSUES.md) and [build instructions](BUILDING.md).
