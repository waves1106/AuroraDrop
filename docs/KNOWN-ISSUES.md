# Known limitations

## v1.1.0 source release

- **Installation and upgrades.** The source release has no installer. An existing installation can fail preflight when its completion marker or service ownership disagrees with the selected path. A successful retry on one machine does not establish in-place upgrade compatibility. Preserve the existing installation and follow the [installation guide](INSTALLATION.md).
- **Signing.** Setup, client and service are unsigned. The engineering installer asks for local machine trust to sign specific components. Trust on one machine cannot establish public publisher identity.
- **Accounts.** Windows Apple ID sign-in, automatic renewal and iCloud contact sync are absent. Existing local identities and Mac imports are retained. Contacts Only blocks requests without a local identity. The peer record filter is not proof of identity.
- **Permissions.** The active console user is a trust boundary for service communication. Remote desktop and fast user switching require further verification. Review permission prompts before enabling plugins.
- **Hardware and reliability.** Adapter support varies. Long sessions, repeated GPU resets, Bonjour and AWDL status reporting, and Relais RSD still require targeted verification. Historical test counts describe earlier builds.
- **Distribution.** Xiaomi Share and Lyra are omitted. No firmware or linked runtime is distributed. See [source availability](../SOURCE-AVAILABILITY.md).

## Historical v1.0.2 issues

- Hardware support depends on wireless adapters, firmware and mode. This is not universal Windows AirDrop support. Experimental Intel/Realtek performance paths are not claimed as validated on every adapter.
- NVIDIA capture-module Section/Mutant growth was reproduced on repeated forced device/swap-chain creation. Normal Aurora window/swap-chain reuse remained bounded in the recorded tests. Forced-recreation evidence is retained; do not describe it as proof that all future paths are leak-free.
- This distribution is based on NekoDrop v2.6.0 with selected fixes through v2.6.6. It is not a complete v2.6.6 baseline upgrade. New upstream URL/drag/theme features and the recorded LocalSend response-address/cancellation compatibility changes are not all incorporated.
- Automatic replacement by an upstream NekoDrop installer remains disabled to protect AuroraDrop. Use reviewed AuroraDrop upgrades.
- The public edition uses the original CC0 arrival sound in place of the maintainer-requested HomePod recording because no redistribution basis for that recording is documented. The recording is not distributed; users can import their own authorized sound. haruudu completion is unchanged.

See [release acceptance](release-v1.0.2/DEVELOPER-MANUAL-ACCEPTANCE.md) and [release gate](release-v1.0.2/RELEASE-GATE.md). Historical evidence is preserved as historical evidence.
