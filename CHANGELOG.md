# Changelog

## 1.1.0 — Aurora Glass (source release)

- Move primary navigation and settings categories to the left. Refine device discovery, file selection, transfer history and plugin permissions.
- Add light, dark and system appearance controls to the redesigned settings. Keep native spectrum effects, the sending orb and sound feedback.
- Integrate the NekoDrop v2.9.0 foundation and selected fixes for service communication, configuration writes and protocol workers.
- Check shared service ownership and bundled dependencies before installation. Retain offline TAP installation and narrow certificate cleanup to matching installation records.
- Resolve updates against AuroraDrop releases and validate the selected installer against its GitHub asset digest.
- Preserve previous layouts with retired helpers and offer a new directory for verified migrations. Refuse unsafe service permissions and ambiguous ownership.
- Exclude Windows Apple ID sign-in and automatic renewal. Keep local identity import and fail closed when Contacts Only has no identity.
- Exclude Xiaomi Share, Lyra, pairing and the associated managed dependency chain.
- Publish source and checksums only. Windows installation, upgrades and binary distribution remain disabled.

The changes to the installer are available for review. Full deployment and rollback remain unverified. See [known issues](docs/KNOWN-ISSUES.md).

## 1.0.2 — Aurora Harmony

Stable public release. Developer Manual Acceptance reports 37/37 PASS; this is a human declaration, not generated automation output. Raw manual long-run timestamps and VM logs have not been independently corroborated.

- Restore single-EXE offline TAP 9.27.0 and Utilities installation, retaining shared-service migration, ownership, consent and no-downgrade protection.
- Preserve GPU spectral rendering, the interactive sending orb, native multi-file selection, NVIDIA bounded resource reuse and sound/visual synchronization.
- Use the existing original CC0 arrival sound in the public release, as explicitly authorized by the maintainer; preserve haruudu completion, custom audio import, mute and fallback support. The complete local edition is retained.
- Include selected NekoDrop stability fixes through v2.6.6, including mDNS recovery, while retaining the v2.6.0 base and AuroraDrop branding.
- Change accepted candidate functionality only through approved version metadata, About text and release packaging/documentation.

## 1.0.1 — Aurora Symphony

First official public binary release; final manual real-device acceptance passed.

- Preserve native AirDrop, concurrent Wi-Fi, the accepted GPU Shader, visual defaults and audiovisual interactions.
- Provide the sending orb, single arrival wave, three-stage completion feedback, audio import, visual presets and transactional shortcut recording.
- Replace CoreJ2K/JJ2000 notification-icon decoding with source-built BSD-2-Clause OpenJPEG 2.5.4.
- Require official TAP-Windows with Utilities as an independent prerequisite, checked before system changes.
- Use inbox Windows signing APIs instead of redistributing SDK signing tools; retain native x64 preflight, temporary-path validation, shared ownership guards, backups and rollback.
- Publish the unchanged accepted installer, runtime ZIP, exact corresponding sources/patches, launcher and SHA-256 values. Anonymous downloads match every accepted asset.

The release tag identifies e14f2988edb55e72c2814182bed72650a6ca4c91. GPL v2, original author acknowledgements and the full upstream commit history remain unchanged. No personal demonstration audio is distributed.
