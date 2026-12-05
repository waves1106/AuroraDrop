# Offline TAP development addendum

The [developer's current alignment policy](upstream-alignment/RELEASE-POLICY.zh-CN.md) supersedes earlier extra engineering gates. #178 and exact-toolchain/byte-reproducibility are not mandatory release conditions. Actual license/source obligations and real installation/hardware acceptance remain in force.

The new local installer revision restores the offline dependency chain. This is not a change to historical v1.0.1 assets or release claims. See [the separate audit](offline-tap/AUDIT.md) for the traced removal commit, official signed driver, source-built Utilities/NSIS wrapper and unresolved publication gates. CoreJ2K and Windows SDK signing tools remain excluded. No formal release is authorized by a successful local build.

# Binary release audit — v1.0.1

Status: published as the first official public binary release, marked Latest. The maintainer confirmed final manual real-device acceptance. Previously audited artifacts were not rebuilt for publication.

## Distribution scope

- SDK signing/packaging tools are not redistributed. The GPL helper uses documented inbox Windows APIs. The [Microsoft SDK REDIST list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) is not treated as a general driver-catalog tool redistribution grant.
- TAP installers, utilities and TAP kernel-driver binaries are not redistributed. Official TAP-Windows with Utilities is installed independently; preflight validates the installed utility and INF. Existing concurrent Wi-Fi selection and ownership logic remain intact.
- CoreJ2K/JJ2000 codec DLLs are absent. Source-built OpenJPEG 2.5.4 retains its BSD-2-Clause license and source; Windows supplies ICC color management.
- The exact application source, modified dependency snapshots, patches, libusb source/static-link recipe, OpenJPEG source, original notices and locked Rust sources accompany the release. Prior verified dependency materials are reused without replacing exact pins with latest-branch links.

## Validation

The accepted source commit is e14f2988edb55e72c2814182bed72650a6ca4c91. [CI](https://github.com/waves1106/AuroraDrop/actions/runs/47266839101), 13 targeted JP2 tests, seven actual-client preview checks, prerequisite fail-closed checks and installer/ZIP integrity passed. The 672 protected runtime files and frozen renderer, signer and shaders match the accepted baseline. The maintainer confirmed installation, bidirectional transfers, concurrent Wi-Fi, image previews and audiovisual acceptance.

All five published assets were anonymously downloaded and matched the accepted SHA-256 values, including the published checksum file. The release tag and the source bundle identify the same accepted commit. Current documentation is maintained separately on main; accepted binaries/source archives are unchanged. No personal audio or private configuration is distributed. The original GPL v2 license, author acknowledgements and complete commit history are retained.

Historical preparation evidence remains in commit history. See [source availability](../SOURCE-AVAILABILITY.md), [notices](../THIRD-PARTY-NOTICES.md) and [the release](https://github.com/waves1106/AuroraDrop/releases/tag/v1.0.1).
