# Scope of the AuroraDrop 1.1.0 source release

The application builds on [NekoDrop v2.9.0](https://github.com/zheznanohana/nekodrop/tree/v2.9.0) at commit 5c4c23ae46796fcba5a6d62edcec706f7687c95e. The repository retains its GPL-2.0-only headers, copyright notices and [credits](upstream/CREDITS.md). Separate terms apply to libraries, artwork, audio and protocol workers.

| Path | Contents |
| --- | --- |
| app | WPF client, service, native spectrum rendering, sound, shell and decoder sources |
| driver and radio directories | Windows proxy and wireless backend sources |
| installer | Deployment templates, permission checks, migration journal and recovery code for review |
| scripts | Build scripts, pinned inputs, component patches, offline tests and relink helpers |
| docs/licenses | Attribution and dependency notices, including historical license records |

## Component boundaries

The [dependency script](../scripts/fetch-deps.ps1) identifies external upstream revisions and firmware inputs. The [TAP input lock](../installer/tap-inputs.lock.json) describes separate downloads. These references are for developers. Firmware, wireless runtime binaries, drivers, TAP and Wintun binaries, MSIX, toolchains and caches are outside the source archive. The private engineering installer is unsuitable for public distribution.

The RTL backend may link libusb statically. Any future binary distribution must address the applicable LGPL terms, including corresponding source and a working relinking route. The [export helper](../scripts/export-relink.py) and [relink recipe](../scripts/relink-rtl.ps1) describe the object inputs. This source release contains no linked RTL executable or object library. Keep the individual worker licenses and any separate firmware restrictions.

Windows sign-in, anisette and automatic renewal are excluded. Existing identity imports are supported without iCloud synchronization. Xiaomi Share, Lyra and QR pairing are excluded together with the in-process Makaretu DNS, Common.Logging and SimpleBase dependencies. Independent Android Share and LocalSend support remain in the project.

[Source availability](../SOURCE-AVAILABILITY.md) · [Third-party notices](../THIRD-PARTY-NOTICES.md)
