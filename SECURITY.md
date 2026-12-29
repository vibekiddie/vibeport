# Security policy

The current version is 2.9.20. Report a suspected vulnerability privately through [GitHub private reporting](https://github.com/vibekiddie/vibeport/security/advisories/new) if enabled. If unavailable, request a private reporting channel from the maintainer without posting sensitive details. Never attach credentials, packet captures, full logs or personal network addresses to a public issue.

Use the signed driver supplied with the verified release bundle. The application, service, installer, uninstaller and DLL are unsigned. The installed VibeportNetwork service runs as LocalSystem. It accepts local sessions from the installed executable path, not arbitrary user-supplied paths, hostnames or shell commands. Any interactive user able to launch that client can control the machine-wide connection. A checksum detects mismatches only when the reference is trustworthy. Keep Windows protection enabled. Inspect changes to startup tasks and elevated code before deploying.

Güvenlik sorunlarını herkese açık hata formunda paylaşma. Özel bildirim kapalıysa hassas ayrıntıları açıklamadan özel iletişim kanalı iste.