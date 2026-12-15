# Build the v1.1.0 desktop projects

Use a clean checkout of tag `v1.1.0` or the release source ZIP. Preserve the Git line-ending rules. TapMac.cs embeds a multiline Windows command whose line endings affect the compiled service hash. Work in a new, user-owned build directory. These steps compile developer binaries and run offline checks. Keep them separate from installed applications.

## Requirements

Use Windows x64, PowerShell 7, the .NET 8 SDK, Visual Studio 2022 C++ Build Tools, MSVC, CMake, Ninja and a Windows SDK with WRL and FXC. Use the matching Windows development kit for driver work. NuGet restore and the pinned OpenJPEG download require network access or prepared local inputs. Allow ample disk space for self-contained .NET output.

## Compile

Run these commands from the project root. Start in a fresh directory on each build. Stop on any nonzero exit code.

```powershell
$ErrorActionPreference = 'Stop'
$native = Join-Path $PWD 'build/native'
./scripts/build-spectral.ps1 -OutDir $native
./scripts/build-jpeg2000.ps1 -OutDir $native
dotnet publish app/client/NekoDrop.csproj -c Release -r win-x64 --self-contained true -o build/client "-p:AuroraNativeOutput=$native"
if ($LASTEXITCODE) { throw 'Client build failed' }
dotnet publish app/service/NekoDrop.Service.csproj -c Release -r win-x64 --self-contained true -o build/service
if ($LASTEXITCODE) { throw 'Service build failed' }
```

The OpenJPEG script verifies the upstream source ZIP. For offline compilation, supply its extracted 2.5.4 source with `-Source` after verifying the original archive against [the published pin](../THIRD-PARTY-NOTICES.md). With a prepared NuGet cache, [publish-rc.ps1](../scripts/publish-rc.ps1) accepts the native output directory as `-FrozenRuntime`, an unused `-Output` path and the cache root as `-Packages`. It also compiles the FlClash helper.

## Verify without installing

```powershell
foreach ($test in 'update','modules','protocol-host','device-roster','drag-float','localization') {
    $p = Start-Process -FilePath "$PWD/build/client/nekodrop.exe" -ArgumentList "--$test-selftest" -PassThru -Wait -WindowStyle Hidden
    if ($p.ExitCode) { throw "$test failed" }
}
& "$PWD/build/service/NekoDropService.exe" --offline-core-selftest
if ($LASTEXITCODE) { throw 'Offline service checks failed' }
```

The service check uses synthetic profiles. Do not register the service, install a driver, import certificates or use the historical packaging scripts. The client alone cannot operate a wireless radio. [Distribution scope](DISTRIBUTION.md) explains which inputs remain external.
