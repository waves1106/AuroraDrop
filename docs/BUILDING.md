# Building from source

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

## Full AuroraDrop candidate

build-release.ps1 builds a new client/native pair and overlays them on an explicitly supplied runtime layer. It preserves communication versions, excludes private phase reports/resources and uses the native lifecycle/ISS template:

```powershell
.\scripts\build-release.ps1 -RuntimeStage 'D:\AuditedRuntime\stage' -Compiler 'D:\InnoSetup7\ISCC.exe' -OutDir "$PWD\build\candidate-01"
```

The runtime path is a builder-supplied input, not an approved AuroraDrop download. Audit it and all redistribution obligations first. Building does not clear a package for public distribution or prove hardware compatibility. See [source availability](../SOURCE-AVAILABILITY.md).

## CI

Source validation compiles the renderer, client and service, runs isolated/offline tests and checks public-source policy. It does not install drivers, switch services or establish MT7922, AWDL, iPhone or concurrent-Wi-Fi acceptance.
