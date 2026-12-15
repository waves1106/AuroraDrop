# Security policy

Do not post Apple ID credentials/tokens, GitHub tokens, Wi-Fi passwords, proxy subscriptions, private keys or unredacted transfer logs in issues. Remove unnecessary device identifiers and personal file names from evidence.

For a suspected vulnerability, use the repository's **Security → Report a vulnerability** private reporting flow when available. If unavailable, ask the maintainer for a private reporting channel without including exploit details or secrets in a public issue. There is no promise of a response deadline or supported-version SLA.

Version 1.1.0 is source-only. If ordinary users can write to an existing privileged service directory, [take the installation out of use](docs/INSTALLATION.md) pending administrator review. Installer code can change shared services, drivers, certificates and networking. Review migration and recovery instructions before running it. Releases must be audited for embedded secrets, third-party redistribution terms and corresponding-source availability before binary publication.
