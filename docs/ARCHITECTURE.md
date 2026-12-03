# Architecture

```mermaid
flowchart TB
  UI[WPF tray and settings] --> Events[Real transfer-event adapter]
  Events --> Feedback[Arrival and completion coordinator]
  Feedback --> GPU[D3D11 and HLSL / DirectComposition]
  Feedback --> Audio[WPF MediaPlayer / Media Foundation analysis]
  UI --> Service[NekoDropService]
  Service --> Radio[Upstream user-mode radio backends]
  Service --> AWDL[Separate AWDL daemon]
  Service --> Engine[Upstream AirDrop and optional LAN workers]
```

AuroraDrop adds a presentation layer without replacing the upstream communication engine or Wi-Fi concurrency implementation. Successful send state comes from the engine terminal event; receive completion verifies stored output. Progress totals alone are not success.

The renderer retains the accepted refined fields and adds a bounded spectral-wave parameter block. Client and native renderer ABI must match. Audio Position anchors a QPC timeline; the native renderer evaluates it each frame. Silent or missing audio uses an independent visual clock. One active audio slot bounds overlap and gives real completion priority over preview/arrival.

Explicit development/test command-line entries branch before production mutex, Shell, service IPC and radio startup. Simulated events remain isolated from the production transfer path. Hosted tests establish code behavior, not hardware acceptance.

GPL-3.0 AWDL/Huawei workers remain separate programs with their original licenses; other components preserve their own terms. See [notices](../THIRD-PARTY-NOTICES.md).
