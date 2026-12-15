# Troubleshooting

Version 1.1.0 is a source release. The following runtime notes refer to configured systems. Consult [installation safety](INSTALLATION.md) before using any maintenance tool.

| Symptom | Check |
| --- | --- |
| No compatible devices | Supported chip/mode, service health, upstream discovery requirements and Apple AirDrop visibility |
| Preflight rejects an old directory | Preserve it; inspect the completion record and shared service path. Follow controlled migration, never invent the record |
| Missing pnputil/netsh/sc | Use native PowerShell/system-tool resolution. x86 processes must address the native system through Sysnative; do not copy utilities into PATH |
| No sound | Check the included public sounds or import a permitted personal audio file and check scene/volume controls; visuals remain available |
| Shortcut cannot be saved | Check duplicates, system-reserved combinations and external registrations; the previous bindings should remain registered |
| Visual timing differs from audio | Check sync mode and clip analysis. Physical device latency is outside the software playback-clock measurement |
| Network interrupted | Follow [offline recovery](RECOVERY.md) and retain the original vendor driver |

When reporting a problem, provide the product version, Windows version, chip/model and precise steps. Redact private paths, device identifiers and credentials; never upload private keys or raw configuration archives. Existing upstream limitations may also apply.
