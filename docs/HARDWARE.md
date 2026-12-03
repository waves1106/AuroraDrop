# Hardware compatibility

AuroraDrop inherits its hardware support from nekodrop v2.6.0. Presence in the upstream catalog is not an AuroraDrop test result.

| Classification | Hardware/configuration | Evidence boundary |
| --- | --- | --- |
| Maintainer-verified | MediaTek MT7922, Windows 11, iPhone | Maintainer reports RC.3 bidirectional transfers, concurrent Wi-Fi and audiovisual acceptance |
| Upstream-supported | Intel AX200/201/210/211 and catalog variants; MediaTek MT7902/7921/7922/7925; Realtek RTL8852BE/CE and RTL8922AE | See pinned [upstream compatibility](https://github.com/zheznanohana/nekodrop/blob/v2.6.0/docs/COMPATIBILITY.md) and `app/service/CardCatalog.cs`; modes vary |
| Experimental/unverified here | BE200/BE201 and upstream experimental features | Do not infer concurrent operation or AuroraDrop acceptance |
| Unsupported | Cards not supported by an active upstream backend | A Bluetooth radio or generic Wi-Fi capability alone is insufficient |

The installer targets Windows x64, Windows 10 build 19041 or later. Only the maintainer's stated Windows 11 environment is verified for AuroraDrop; other Windows/Apple versions require testing. Follow the exact upstream chip/PCI ID and mode guidance rather than matching the marketing name alone.
