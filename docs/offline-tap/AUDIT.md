# Offline TAP inputs and redistribution audit

**Superseded policy (2026-12-05):** the developer's [upstream alignment policy](../upstream-alignment/RELEASE-POLICY.zh-CN.md) takes precedence. A reply to #178, an exact historical compiler version and byte-identical signed-driver reproduction are not independent release requirements. The following is the preserved earlier audit snapshot, not the current release gate.

Status: local candidate only. Public redistribution clearance remains **Pending**; no release authorization.

## Historical removal

Commit `76e492f40937a889b8fd45465ebc36176039abe2` (Unbundle TAP prerequisite and replace JP2 with OpenJPEG) changed 27 files, 457 insertions and 94 deletions. It removed the upstream download/signature/staging/silent-install path, introduced external prerequisite validation and changed release notices. This was a deliberate audit workaround, not missing upstream functionality. Historical evidence remains under `build/phase7/release-closure-01`. The official 9.24.7-I601 executable SHA-256 is `1c44e77ab148ddfb174de8041100efc38c4f23500183faff88f9badac5782e3c`.

That archive contains the 9.24.7 source commit, original NSIS script, ShellLink source package and Microsoft DevCon provenance research. It did not prove all inputs to that complete historical executable. We do not assert that gap is solved, restore CoreJ2K, or restore SDK signing binaries.

## Upstream mechanism retained

Both NekoDrop v2.6.0 and v2.6.6 download official `tap-windows-9.24.7-I601-Win10.exe` **at build time**, verify a Valid OpenVPN Authenticode signature, embed it as `tap-windows.exe`, and invoke `/S /SELECT_UTILITIES=1` when TAP or Utilities are absent. setup-tap matches ComponentId `tap0901` and interface GUID, reuses its dedicated aliases, and otherwise creates/renames a new adapter. The installer is not dependent on the end user's Internet connection.

The original NSIS post-install can globally update matching TAP devices; its global uninstaller/delete-all batch can remove other VPN adapters. AuroraDrop must not call those paths on rollback or uninstall. The new wrapper omits global uninstall/delete-all utilities, and AuroraDrop removes only a proven newly-created GUID+PnP identity recorded in its protected ownership journal.

## Candidate inputs

| Component | Exact input / evidence | Treatment |
|---|---|---|
| TAP driver | Official OpenVPN release 9.27.0, commit `0cad8664c2a51832df61f2e1853b6da317d1c129`; `dist.win10.zip` SHA-256 `36e2609b7ceefedcb978ce5c48caf9e0e5af83423717c4e2e3c1d7ebca8f62a5` | Only amd64 INF/SYS/CAT, byte-identical; Microsoft signatures and catalog membership checked |
| TAP source | Tag 9.27.0 archive SHA-256 `9348c6142e9a676e8dc0408062957fe4d80baf224d080b8e2b9e519b7ad7f3e8` | Complete source, COPYING, GPL text, WDK exception, version.m4 and buildtap.py retained |
| NSIS wrapper | TAP 9.27.0 installer script plus `scripts/build-tap-bundle.ps1` | Marked AuroraDrop source-built derivative; x64 only; no global uninstaller/delete-all; silent failure returns nonzero |
| DevCon | OpenVPN/Windows-driver-samples `f4caadeffb5b14b50ae37de5c9c06d72ead6a149` | Compiled from exact MS-PL source with `/MT`; no redistributed WDK DevCon binary |
| tapctl | OpenVPN v2.6.10 commit `ba0f62fb950c56a0f992b1f8269bdeac209d4e55` | Compiled from unchanged GPL-2.0 source plus disclosed config.h; per-device creation via DiInstallDevice |
| NSIS | Official NSIS 3.13 binary archive and matching complete source | Full sources and zlib/bzip2/CPL notices retained; compiler stays a build input |
| ShellLink | Archived DLL exactly matches TAP tag DLL: `d1d1642f3e70386af125ec32f41734896427811770d617729d8d5ebdf18f8aa7` | Permissive original notice and source archived; plugin unused and not embedded by the candidate |

The original 9.24.7 driver is affected by [CVE-2024-1305](https://community.openvpn.net/Security%20Announcements/CVE-2024-1305/source); the [9.27.0 official release](https://github.com/OpenVPN/tap-windows6/releases/tag/9.27.0) contains the fix. We therefore do not silently install or downgrade to 9.24.7. The 9.27.0 release offers signed driver archives/MSM modules, not a standalone OpenVPN-signed NSIS executable. The new installer must not be advertised as such.

## Distribution obligations and unresolved scope

The local companion source package supplies exact TAP/DevCon/tapctl/NSIS sources, licenses, original notices, generated files and build scripts, rather than a latest-branch link. Modified NSIS source is plainly identified. Microsoft compiler/SDK/WDK executables are not included; static user-mode runtime and driver-related WDK terms remain distinct from permission to redistribute SDK tools.

Remaining publication review: confirm the complete signed official driver binary/source/toolchain correspondence and applicable WDK binary distribution terms meet the project's previously required standard. This is not resolved by another project's redistribution, a valid signature, or our source-built wrapper alone. If publisher clarification is needed, obtain it before public distribution. No contact with third parties is performed by this task.

The technical source-input gap for our own wrapper/utilities is addressed by source builds; this does not retroactively certify the old official executable or claim a legal approval. Local build and mock tests are separate from public clearance and real installation acceptance.
