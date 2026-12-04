# Source availability — v1.0.1

The original GPL v2 license, upstream ancestry and author acknowledgements remain unchanged. The public v1.0.0 source tag stays at a5f6bfb89b47e95aee7de2d36a6d63eb415f0280. Changed binary releases use v1.0.1 and the exact source commit recorded in BUILD-PROVENANCE.json.

## Resolved distribution blockers

- **SDK signing tools:** none are redistributed. The source-built GPL signing helper uses inbox Windows APIs; SDK tools are build-machine dependencies only.
- **TAP-Windows6:** no TAP installer, utility or kernel-driver binary is redistributed by AuroraDrop. Install official TAP-Windows with Utilities independently from the [OpenVPN release server](https://build.openvpn.net/downloads/releases/). The accepted environment uses 9.24.7.601. Preflight verifies the installed utility signature and tap0901 INF before system changes. Existing adapter selection, ownership and concurrent Wi-Fi mechanisms remain unchanged. Missing prerequisites stop installation; concurrent mode is not silently removed.
- **CoreJ2K/JJ2000:** neither codec DLL is shipped or referenced by the client. OpenJPEG 2.5.4 (BSD-2-Clause) replaces only JPEG 2000 notification-icon decoding. Its [original source](https://github.com/uclouvain/openjpeg/tree/v2.5.4), original license and the GPL wrapper/build scripts are provided. Windows supplies ICC color management; no color-profile/font/audio asset is redistributed.

## Corresponding source

The companion AuroraDrop-v1.0.1-Source.zip contains the exact application commit, fixed patched winawdl/devourer/OWL/radiotap and worker snapshots, exact patches, libusb 1.0.30 source with its vcpkg recipe, OpenJPEG 2.5.4 source, and rebuilding instructions/manifests. These extend the verified Phase 07.1 materials; latest-branch links are not substituted for exact inputs. Full RTL program/library source and build scripts permit rebuilding/relinking the static libusb combination. GPL-3.0 AWDL/Huawei components remain separate processes under their own licenses. Firmware and Wintun retain their original separate binary terms.

Build the communication stack with the included original scripts in a fresh checkout; see docs/BUILDING.md. Fixed worker sources and their distributed Python files are both included. Compiler/Windows system components are ordinary build/system dependencies, not purported AuroraDrop source.

## Final publication gate

The former bundled TAP and CoreJ2K authorization questions no longer apply to the new payload. Automated checks do not replace manual acceptance of the new installation/signing path, notification icons and concurrent Wi-Fi. The candidate remains a draft until that acceptance is recorded. The final Release must include Setup, runtime ZIP, standalone launcher, corresponding source and SHA256SUMS.txt, then verify anonymous asset downloads. No personal audio or private settings are included. The runtime ZIP is not portable.
