# Compatibility and requirements

The desktop projects target .NET 8 WPF on Windows x64, Windows 10 build 19041 or later. A successful build does not establish wireless compatibility.

Native AirDrop depends on the exact wireless adapter, device ID, firmware and operating mode. The source includes Intel, MediaTek and Realtek backend code. See the [service catalog](../app/service/CardCatalog.cs) and [installer checks](../installer/install.ps1). A family name alone cannot establish support.

No driver, wireless firmware, TAP installer or MSIX is distributed with v1.1.0. The offline UI checks require no phone or system service. See [installation safety](INSTALLATION.md).
