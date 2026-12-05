# Known issues — AuroraDrop v1.0.2

- Hardware support depends on wireless adapters, firmware and mode. This is not universal Windows AirDrop support. Experimental Intel/Realtek performance paths are not claimed as validated on every adapter.
- NVIDIA capture-module Section/Mutant growth was reproduced on repeated forced device/swap-chain creation. Normal Aurora window/swap-chain reuse remained bounded in the recorded tests. Forced-recreation evidence is retained; do not describe it as proof that all future paths are leak-free.
- This distribution is based on NekoDrop v2.6.0 with selected fixes through v2.6.6. It is not a complete v2.6.6 baseline upgrade. New upstream URL/drag/theme features and the recorded LocalSend response-address/cancellation compatibility changes are not all incorporated.
- Automatic replacement by an upstream NekoDrop installer remains disabled to protect AuroraDrop. Use reviewed AuroraDrop upgrades.
- The public edition uses the original CC0 arrival sound in place of the maintainer-requested HomePod recording because no redistribution basis for that recording is documented. The recording is not distributed; users can import their own authorized sound. haruudu completion is unchanged.

See [release acceptance](release-v1.0.2/DEVELOPER-MANUAL-ACCEPTANCE.md) and [release gate](release-v1.0.2/RELEASE-GATE.md). Historical evidence is preserved as historical evidence.
