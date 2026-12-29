# 2.9.20 release checks

**Distribution hold.** The 2.9.19 antivirus findings and the exact driver build provenance remain unresolved. Local package checks do not constitute clearance.

1. Confirm ownership of vibekiddie/vibeport and enable private vulnerability reporting. Check src/Updates.cs if the owner or repository changes.
2. The local archive matches the packaged files. The driver differs from the official builds listed in THIRD-PARTY.md. Provide matching source and build information before public redistribution. Confirm licensing of the original code and artwork.
3. On Windows x64 run build-setup.cmd. Verify both ZIPs and the Setup EXE against out/SHA256SUMS.txt. Test missing .NET, declined UAC, desktop shortcut, repair and removal on a disposable VM.
4. On an isolated Windows profile, install the package, inspect the Start menu link, switch language, check tray and login behavior, disconnect and quit. Run Update over an open 2.9.9 installation, then run Repair with the same version. Check delayed sign-in and portable login separately. Confirm version 2.9.20 and test removal with login startup enabled. Record the MSI result, reboot prompt and remaining service and login entry. Do not run an older filter at the same time.
5. Check a real connection with diagnostics off and then on. Confirm the desktop report and LastCheck only update after consent. Check missing files, permission errors and cancellation. Confirm optional release lookup with a published stable tag. Check service loss, resume from sleep and a real network change. Verify both download types against a newer stable release. Do not publish personal logs.
6. The public workflow only compiles the client. Prepare drafts separately and review all outstanding findings before publication.
