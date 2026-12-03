# Source availability and binary release gates

The public source is based on nekodrop v2.6.0 and the maintainer-accepted RC.3 feature baseline. Upstream ancestry and contributor identities are retained. Internal development reports and machine-specific history remain local; release preparation is a new derivative commit, not a claim of original authorship for upstream code.

Application, service, native renderer, radio integration, driver source and upstream dependency/build scripts are included. External dependencies are pinned in scripts/fetch-deps.ps1; patches remain in scripts/. Their original licenses apply. The root GPL v2 license has not been replaced or upgraded.

## Binary publication gates

The proposed full payload reuses upstream service/radio/driver/protocol binaries. Before distribution, corresponding-source obligations must be met for the exact binaries, dependency revisions and modifications. Links to latest branches or license texts alone do not establish that correspondence.

Two unresolved gates remain:

1. The payload includes Windows SDK packaging tools, including SignTool and side-by-side DLLs. The [Microsoft REDIST list](https://learn.microsoft.com/en-us/legal/windows-sdk/redist) permits the listed package for MSIX/MSIXBUNDLE packing-related purposes under stated conditions. The existing installation also uses signing tools for driver catalogs. The complete redistribution/use basis for this payload has not been established.
2. The complete corresponding-source/provenance set for reused GPL binaries, including the legacy TAP installer and patched native dependencies, has not been finalized against the exact payload.

No stable v1.0.0 installer or full runtime ZIP is therefore published. Compilation and regression success do not waive these gates. A draft release records the candidate; reviewed source and documentation are the current public deliverable. Existing installations are unaffected.

## Building and future distribution

See [building](docs/BUILDING.md) and [notices](THIRD-PARTY-NOTICES.md). A locally supplied runtime layer must be audited before resulting packages are redistributed. A later binary release must identify its exact source commit, provide SHA-256 checksums and corresponding-source materials, and verify anonymous downloads. Do not substitute renamed RC.3 artifacts.

No personal audio or private configuration is provided. Missing audio uses visual feedback. A full runtime ZIP remains an installed-runtime payload, not a portable application.
