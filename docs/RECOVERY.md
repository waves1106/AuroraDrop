# Uninstallation and offline network recovery

Keep original installation and driver backups until the new installation has been accepted. AuroraDrop and nekodrop share system components. A shared service belonging to another directory is a reason to stop, not to bypass the uninstaller guard.

## Recover Windows Wi-Fi first

1. Finish or abandon active work deliberately, then exit clients normally.
2. If a driver takeover has disrupted networking, manually stop `NekoDropService` in Services and temporarily disable automatic startup to prevent another takeover.
3. In Device Manager select only the affected physical Wi-Fi card. Use **Update driver → Browse my computer → Let me pick** to select its vendor driver, or the previously saved vendor INF. Do not remove unrelated adapters or delete driver packages indiscriminately.
4. Confirm **WLAN AutoConfig** is running, reconnect using Windows and verify DNS/HTTPS connectivity. AirDrop can remain disabled while ordinary Wi-Fi is restored.

## Uninstall or roll back the application

Inspect the shared service binary path and completion record. Use the matching installation's supported uninstall workflow only when it owns the shared components. Preserve received files and settings backups. Do not execute an archived old uninstaller merely to remove its registration.

If rolling back after shared components changed, restoring client files alone is insufficient. Use the known-good upstream installer/driver recovery procedure for the intended original directory and verify service, driver and Shell ownership. Preserve current logs and configuration before restoring an older settings copy. Do not bulk-delete root certificates, OEM INF packages, Apple ID state or network secrets.

Restore/uninstall scripts can change drivers and remove files; they are not offline regression-test entry points. Read them and confirm their scope before execution.
