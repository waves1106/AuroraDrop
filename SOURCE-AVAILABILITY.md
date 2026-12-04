# Source availability and binary release gates

The public source is based on nekodrop v2.6.0 and the maintainer-accepted RC.3 feature baseline. Upstream ancestry and contributor identities are retained. Internal development reports and machine-specific history remain local; release preparation is a new derivative commit, not a claim of original authorship for upstream code.

Application, service, native renderer, radio integration, driver source and upstream dependency/build scripts are included. External dependencies are pinned in scripts/fetch-deps.ps1; patches remain in scripts/. Their original licenses apply. The root GPL v2 license has not been replaced or upgraded.

## Binary publication gates

The proposed full payload reuses upstream service/radio/driver/protocol binaries. Before distribution, corresponding-source obligations must be met for the exact binaries, dependency revisions and modifications. Links to latest branches or license texts alone do not establish that correspondence.

Phase 07.1 prepares an **unreleased 1.0.1 candidate**. The public v1.0.0 source tag remains at a5f6bfb89b47e95aee7de2d36a6d63eb415f0280; it must not be moved to the changed installer sources.

The SDK packaging-tool dependency has been removed from the candidate payload. A source-built GPL-2.0-only helper signs DLL/CAT files and the sparse MSIX using inbox Windows signing APIs. No SignTool, SDK mssign32/wintrust/AppxSip, or companion SDK packaging manifests are shipped. The [SDK REDIST list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) restricts its packaging-tool group to specified MSIX-related purposes; it does not provide a general driver-catalog redistribution basis. This candidate avoids relying on such a grant. SDK tools may still be used on a licensed build machine.

The corresponding-input collector exports fixed revisions, patched working snapshots, per-file SHA-256 values and exact Git patch files for winawdl, devourer, OWL, radiotap and the optional protocol workers. Root application/service/radio/UMDF/Shell sources and build scripts are in this repository. libusb 1.0.30 is statically linked into the GPL-2.0 RTL process; its full source and exact vcpkg port recipe must accompany binary publication, enabling rebuilding/relinking with modified libusb. Firmware and Wintun retain their separate binary licenses.

**Publication is still blocked:**

1. The reused TAP installer is exactly OpenVPN's tap-windows-9.24.7-I601-Win10.exe (SHA-256 1c44e77ab148ddfb174de8041100efc38c4f23500183faff88f9badac5782e3c). Commit eb764efe1579dc0d9d64a64186b16491af37de88 identifies source version 9.24.7.601 and includes driver/NSIS build scripts. This is a concrete historical source candidate, not a publisher-confirmed build-input record for every executable/plugin in that installer. The similarly named 9.24.7 ZIP contains precompiled drivers, not complete source. The remaining correspondence evidence must be resolved, or a replacement built from fully recorded inputs must pass separate driver compatibility acceptance.
2. CoreJ2K 2.4.2.112 declares BSD-3-Clause, but its same NuGet package retains COPYRIGHT-JJ2000-5.1 with a restriction concerning nonconforming JPEG 2000 products. The relationship between that retained notice and the claimed BSD grant is not established by package metadata alone. The exact texts are preserved under docs/licenses/runtime. No claim of definitive infringement is made; unqualified GPL binary clearance is withheld pending adequate rights clarification or a reviewed replacement.

See [binary release audit](docs/BINARY-RELEASE-AUDIT.md) for evidence, affected files and alternatives. Upstream publication and successful CI are provenance/engineering evidence, not substitutes for redistribution rights.

No stable v1.0.0 installer or full runtime ZIP is therefore published. Compilation and regression success do not waive these gates. A draft release records the candidate; reviewed source and documentation are the current public deliverable. Existing installations are unaffected.

## Building and future distribution

See [building](docs/BUILDING.md) and [notices](THIRD-PARTY-NOTICES.md). A locally supplied runtime layer must be audited before resulting packages are redistributed. Candidate packages include BUILD-PROVENANCE.json identifying their source commit; companion audit materials identify exact payload/dependency hashes. These materials are not labeled complete corresponding source until the open gates above pass. A later cleared binary release must publish its checksums and complete source materials and verify anonymous downloads. Do not substitute renamed RC.3 artifacts.

No personal audio or private configuration is provided. Missing audio uses visual feedback. A full runtime ZIP remains an installed-runtime payload, not a portable application.
