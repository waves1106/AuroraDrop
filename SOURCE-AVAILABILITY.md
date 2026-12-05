# Development candidate: offline TAP restoration

The local `1.0.2-rc.3.offline1` installer revision restores offline dependencies. It is **NO-GO, not a public release**. Its application payload remains rc.3 commit `642c5bb`; only installer/dependency work changes. See [offline TAP audit](docs/offline-tap/AUDIT.md). The companion TAP corresponding-source archive contains OpenVPN TAP 9.27.0 source, the exact source-built DevCon and tapctl inputs, NSIS sources, licenses, generated installer script/configuration and rebuild recipes. The signed vendor driver is unchanged; the surrounding installer is an explicitly marked AuroraDrop derivative, not an OpenVPN-signed executable. Public redistribution clearance and clean offline Windows acceptance remain pending.

The following section records the unchanged historical v1.0.1 release; its external-TAP policy does not describe this new local candidate.

# Source availability — v1.0.1

The original GPL v2 license, upstream ancestry and author acknowledgements remain unchanged. The first official binary release is v1.0.1 — Aurora Symphony. Its tag identifies accepted source commit e14f2988edb55e72c2814182bed72650a6ca4c91, matching the unchanged accepted source bundle and BUILD-PROVENANCE.json. The earlier source-only tag was retired after successful publication and anonymous verification; complete commit history is retained.

## Resolved distribution blockers

- **SDK signing tools:** none are redistributed. The source-built GPL signing helper uses inbox Windows APIs; SDK tools are build-machine dependencies only.
- **TAP-Windows6:** no TAP installer, utility or kernel-driver binary is redistributed by AuroraDrop. Install official TAP-Windows with Utilities independently from the [OpenVPN release server](https://build.openvpn.net/downloads/releases/). The accepted environment uses 9.24.7.601. Preflight verifies the installed utility signature and tap0901 INF before system changes. Existing adapter selection, ownership and concurrent Wi-Fi mechanisms remain unchanged. Missing prerequisites stop installation; concurrent mode is not silently removed.
- **CoreJ2K/JJ2000:** neither codec DLL is shipped or referenced by the client. OpenJPEG 2.5.4 (BSD-2-Clause) replaces only JPEG 2000 notification-icon decoding. Its [original source](https://github.com/uclouvain/openjpeg/tree/v2.5.4), original license and the GPL wrapper/build scripts are provided. Windows supplies ICC color management; no color-profile/font/audio asset is redistributed.

## Corresponding source

The companion AuroraDrop-v1.0.1-Source.zip contains the exact application commit, fixed patched winawdl/devourer/OWL/radiotap and worker snapshots, exact patches, libusb 1.0.30 source with its vcpkg recipe, OpenJPEG 2.5.4 source, and rebuilding instructions/manifests. These extend the verified Phase 07.1 materials; latest-branch links are not substituted for exact inputs. Full RTL program/library source and build scripts permit rebuilding/relinking the static libusb combination. GPL-3.0 AWDL/Huawei components remain separate processes under their own licenses. Firmware and Wintun retain their original separate binary terms.

Build the communication stack with the included original scripts in a fresh checkout; see docs/BUILDING.md. Fixed worker sources and their distributed Python files are both included. Compiler/Windows system components are ordinary build/system dependencies, not purported AuroraDrop source.

## Published release

Final manual installation, signing-path, notification-preview, bidirectional-transfer, concurrent Wi-Fi and audiovisual acceptance has passed. [v1.0.1 — Aurora Symphony](https://github.com/waves1106/AuroraDrop/releases/tag/v1.0.1) is the first official public binary release and the Latest Release. Setup, runtime ZIP, launcher, corresponding source and SHA256SUMS.txt are published; every release asset was anonymously downloaded and checked against the accepted local SHA-256 values. The accepted artifacts were not rebuilt for publication.

The tag/source archive preserve the exact accepted snapshot. Current documentation on main records the completed release status; historical preparation text in the snapshot does not supersede the published Release notes. The former bundled TAP/CoreJ2K authorization questions do not apply to this payload. No personal audio/private settings are included. The runtime ZIP is not portable.
