# Standalone composition lifetime probe

`MinimalComposition.cpp` uses only the Windows SDK and CRT. It loads no Aurora library, shader, WPF, audio or network engine. It does not inject code, change NVIDIA imports, close vendor-owned handles, or change driver/Overlay settings. `NtQueryInformationProcess` and `NtQueryObject` read its own process's handle type counts (Windows x64 layout); these undocumented diagnostic queries can fail on another Windows build. They are not application dependencies.

Build from PowerShell using a **new** output directory:

```powershell
./scripts/diagnostics/Build-MinimalComposition.ps1 -OutputDirectory E:/Diagnostics/Composition-Run01
```

Run each command in a separate process with a new CSV path:

```powershell
./MinimalComposition.exe reuse 300 hardware composition reuse.csv
./MinimalComposition.exe rebuild 300 hardware composition swap-rebuild.csv
./MinimalComposition.exe device-rebuild 300 hardware composition device-rebuild.csv
./MinimalComposition.exe device-rebuild 300 hardware swap-only without-dcomp.csv
./MinimalComposition.exe device-only 300 hardware composition device-only.csv
./MinimalComposition.exe device-rebuild 300 warp composition warp.csv
```

`reuse` creates one device and one swap chain. `rebuild` retains the device while creating/destroying a swap chain each cycle. `device-rebuild` creates/destroys both each cycle. `device-only` creates no swap chains. Successful swap-chain create/destroy counts are recorded explicitly. Every ComPtr is released normally; composition roots/content detach before release, the context clears and flushes, and there is a ten-second cooldown before process exit. The same hidden 64×64 non-activating HWND is used across cycles. Clear/Present uses no shader; HWND, audio, full-screen interaction and worker-thread churn are deliberately excluded. This is a device-generation pressure probe, not a simulation of normal Aurora show/hide.

Compare post-warmup Section/Mutant counts and continuous trends, not just initial/final totals. A loaded `nvspcap64.dll` does not establish whether its capture behavior is enabled. Record official NVIDIA App setting changes performed by the developer, use the same EXE hash and fresh processes, and repeat both on/off states. WARP is a software control, not a second physical GPU test.

The old `nv-import-trace.py` is retained as historical rc.2 diagnostic source. **Do not execute it for the current stability gate:** it patches imports and is excluded by the current no-hook requirement. Historical stack records must be identified as historical. Only the read-only standalone probe is used in this round.

## Native picker harness

Build an independent test host against an existing complete candidate runtime:

```powershell
./scripts/diagnostics/Build-PickerHarness.ps1 -CandidateDirectory E:/Candidate/stage -OutputDirectory E:/Diagnostics/Picker-Run01
./PickerHarness.exe --cycles 100 --select-files --output E:/Diagnostics/Picker-Evidence01
```

Reserve the interactive desktop before running it. Orb/arrow/text/collapse use actual Windows mouse events, followed by a real Windows common dialog. A separate process uses an MTA thread for UI Automation, per [Microsoft's threading requirements](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-threading). It identifies the filename Edit under the native filename control, uses [ValuePattern.SetValue](https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.valuepattern.setvalue) for complete quoted absolute paths and reads the value back before invoking Open. It never uses SendKeys or accesses the clipboard, and does not change the user's IME configuration. Chinese names, spaces and multi-selection are checked against the actual production file collection.

The driver only examines dialogs belonging to the explicitly supplied test PID. It records foreground ownership, keyboard layout, supplied/readback text, native errors and automation failures. A host watchdog closes only its own native dialogs after a deadline. Driver and host exit normally; a stuck owned driver can be terminated after the run. Fixture creation and every request/response use fresh evidence paths; no previous run is replaced. No radio initializes and no real file transfer takes place: the target is labelled simulated. A successful file selection does not establish iPhone transfer acceptance.

The candidate assembly is referenced/copied unchanged, and its SHA256 is checked by the build script. The host uses .NET 8 with the candidate's package dependencies. It has its own executable/runtime identity; it is not a new AuroraDrop application release. Do not use the earlier packaged SendKeys test entry for Chinese filename selection.
