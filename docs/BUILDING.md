# Building from source

Current v1.0.2 development follows [upstream alignment](upstream-alignment/REPORT.zh-CN.md). TAP 9.27.0 is bundled from the existing OpenVPN NSIS source and unmodified signed driver; the older external-TAP instructions below record v1.0.1 only. Prepare the bundle using scripts/build-tap-utilities.ps1 and scripts/build-tap-bundle.ps1, then supply -TapBundle to the existing full-build or packaging script. Dependency acquisition is a build-time activity; the resulting installer does not download dependencies. The source delivery includes the pinned inputs and generated NSIS script, plus exact worker sources. Compiler versions describe the build environment, not an extra license permission requirement. Follow the delivered README-SOURCE for the candidate's actual source commit and recipe.

## Tools

Use Windows x64, PowerShell, Git, Python 3, .NET 8 SDK, Visual Studio C++ Build Tools and a Windows SDK including FXC. Full driver builds additionally require WDK/UMDF tools, Rust and upstream dependency toolchains. Inno Setup 7.1.1 x64 is required for the current native-x64 installer syntax.

## Client and renderer

From a clean checkout, use new output directories:

```powershell
.\scripts\build-spectral.ps1 -OutDir "$PWD\build\native"
dotnet publish .\app\client\NekoDrop.csproj -c Release --self-contained true -o .\build\client -p:AuroraNativeOutput="$PWD/build/native"
.\build\client\nekodrop.exe --symphony-selftest --output "$PWD\build\offline-tests"
```

Do not start a development build without its explicit test/preview switch alongside an installed production client. Client/native ABI must match. The offline suite generates its own PCM fixture and does not need personal sounds or perform real transfers/driver changes.

## Full native stack

Retained upstream scripts fetch pinned dependencies and build radio backends, AWDL, helpers and the register-proxy driver. Read scripts/fetch-deps.ps1 and scripts/build-installer.ps1 first. The upstream full build replaces its own build/stage; use a separate checkout and preserve existing output. Installation is not a compilation test.

## Full AuroraDrop package

build-release.ps1 builds a new client/native pair and overlays them on an explicitly supplied runtime layer. It preserves communication versions, excludes private phase reports/resources and uses the native lifecycle/ISS template:

```powershell
.\scripts\build-release.ps1 -RuntimeStage 'D:\AuditedRuntime\stage' -Compiler 'D:\InnoSetup7\ISCC.exe' -OutDir "$PWD\build\candidate-01"
```

The runtime path is a builder-supplied input, not an approved AuroraDrop download. Audit it and all redistribution obligations first. Building does not clear a package for public distribution or prove hardware compatibility. See [source availability](../SOURCE-AVAILABILITY.md).

## CI

Source validation compiles the renderer, client and service, runs isolated/offline tests and checks public-source policy. It does not install drivers, switch services or establish MT7922, AWDL, iPhone or concurrent-Wi-Fi acceptance.

## Signing and corresponding-input review (v1.0.1)

The full package builder also compiles installer/signing/AuroraSigning.cpp. Test it in a new directory with scripts/test-signing.ps1, then run scripts/test-signing-powershell.ps1 under native Windows PowerShell 5.1. These tests sign isolated copies with memory-only test certificates, check tampering and do not install a driver/package or trust certificates. The generated-fixture test uses SDK MakeAppx on the build machine only. Do not run self-tests against a publish directory while packaging is copying that directory.

Use scripts/collect-corresponding-source.py with --dependencies pointing to prepared third_party inputs and --output pointing to a new directory. It verifies the fixed checkout revisions, exports modified tracked files, records their hashes and supplies exact Git patches. Root scripts/patch-awdl.py and patch-radio-rtl.py must reconstruct those modified inputs from the pins. The application/root build source must be archived from the exact BUILD-PROVENANCE.json commit. Add the full libusb source/port recipe ; TAP is installed independently and is not redistributed; an export containing unrelated latest source is insufficient.

scripts/collect-rust-notices.py takes the fixed WirDrop Cargo.lock, a Cargo registry archive cache and a new output directory. It downloads missing original crates from crates.io using Windows curl, checks every Cargo.lock SHA-256 and exports original license/notice files and an inventory. The result conservatively includes all locked registry packages; this does not mean every optional crate is linked into both Windows helpers.

These collectors produce auditable inputs, not legal approval. See [the completed binary release audit](BINARY-RELEASE-AUDIT.md). No stable binary publication is authorized by compilation alone.

## Phase 07.2 delta

Build scripts/build-jpeg2000.ps1 before publishing the client, then run scripts/test-jpeg2000.ps1. The OpenJPEG source ZIP is pinned by SHA-256. The release builder accepts -FrozenNative to reuse the accepted renderer/signer only when their source files are unchanged, and -OpenJpegSource for the verified extracted archive. It omits TAP/CoreJ2K binaries while preserving original input files. Ship the standalone Start-AuroraDrop-Setup.ps1 beside the installer. TAP is independently installed by the user, never by this build.
