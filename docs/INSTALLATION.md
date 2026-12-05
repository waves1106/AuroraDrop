# Installation — AuroraDrop v1.0.2 — Aurora Harmony

The intended full installer is AuroraDrop-v1.0.2-Setup-x64.exe. Download all release assets from the official AuroraDrop GitHub Release and verify SHA256SUMS.txt.

1. Save active transfers and back up the current application/settings. Keep the existing NekoDrop/AuroraDrop directory until migration is verified.
2. Double-click Setup, approve Windows elevation and choose the installation directory.
3. Setup installs required bundled TAP 9.27.0 and Utilities offline. No manual dependency download or PowerShell command is needed. Compatible newer drivers are reused. Bundled private tools cover missing Utilities without downgrading another VPN's driver.
4. Approve shared NekoDrop service migration or shared TAP repair only when intended. Refusing consent stops before those changes. Original paths and ownership/recovery records are retained.
5. Start AuroraDrop, check the selected wireless mode and perform an actual transfer. The public CC0 arrival sound and haruudu completion are already configured defaults; optional custom audio and mute are in Settings.

Do not run the previous application's uninstaller while the new installation owns shared service, certificate, driver or Shell identities. AuroraDrop uninstallation does not invoke TAP's global delete-all/uninstaller to remove other VPN adapters. See RECOVERY.md.

The runtime ZIP is complete but not portable. Copying a few DLLs is not an upgrade. Preserve user configuration and custom audio. Record the build identity and logs for any failure; do not post private credentials or unredacted account/network material.

Developer Manual Acceptance reports installation/upgrade 7/7 and clean-VM 5/5 PASS. Detailed VM evidence and manual long-run timestamps are awaiting corroboration. See release-v1.0.2/DEVELOPER-MANUAL-ACCEPTANCE.md; this statement is not an automated installation log.
