# Installation and controlled migration

Binary downloads are withheld until redistribution and corresponding-source checks are complete. Do not use a renamed RC archive as the official v1.0.0 release. See the [release status](../SOURCE-AVAILABILITY.md).

## Before installation

Save active work and transfers. Confirm supported hardware. Retain an offline copy of the original vendor Wi-Fi driver and a known-good recovery route. Back up both application directories and ordinary settings without overwriting the only copy. Keep private Apple ID and network material on your own machine.

AuroraDrop uses the shared `NekoDropService`, register-proxy driver, driver-signing certificate, nekodrop Shell identity and upstream communication configuration. Administrator approval may be required and networking can be interrupted. Do not run a previous version's uninstaller to clean only one application directory.

## Existing nekodrop or RC installations

Exit clients normally. Check the service binary path and keep the original directory intact. The installer rejects a nonempty target without a valid completion record, even when a service switch is permitted. Never forge that record. A working old installation can lack the newer record; this does not mean its files are disposable.

Only after verifying a complete backup, an intentional manual migration can preserve the whole old directory under a new archive name and use a fresh target. Do not delete its contents or shared certificates. If the user cancels migration, restore the original directory name before resuming use. An existing completion record and shared service must agree before an in-place transaction is allowed.

The native x64 launcher/preflight validates required system tools, administrator state and actual temporary paths before mutations. Inspect its logs; setting TEMP alone is not proof of correct extraction after UAC. Review the configured target and explicit shared-service switch. Keep logs if any check fails.

## After installation

Check the completion record, product version, service path and Windows network first. Start only the intended client. Import audio through Settings → UI if desired. Verify actual sending and receiving, hiding/restoring, shortcuts and network concurrency on your own hardware.

A full payload ZIP is not portable and does not perform service/driver/Shell configuration. Manual copying of a few DLLs is not a supported upgrade method. [Recovery](RECOVERY.md).
