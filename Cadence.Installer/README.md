# Cadence.Installer

Phase 12 owns this folder.

What is here now:

- `cadence.nsi` — the per-user installer. No administrator anywhere: it installs into `%LOCALAPPDATA%\Programs\Cadence`,
  adds Start menu and desktop shortcuts, offers the startup task as a ticked-or-not component (asked of the core, so the
  registration is the one `cadence setup startup-task --apply` makes), writes the Add/Remove Programs entry under HKCU, and
  uninstalls with a question about the user's data rather than a decision about it. It never writes to the store.
- `build.ps1` — publishes the shell self-contained, writes the bill of materials for both halves of the product (the shell's
  NuGet graph, the core's `Package.resolved`, and the toolchains that built them), builds the installer, signs it only when
  a certificate is handed to it, and writes the SHA-256 beside the output. `-SkipPublish` reuses the shell already published
  in `build/installer/app`, which is how the CI job builds a second version (1.0.1) for the upgrade exercise without
  publishing the whole app twice.
- The CI job "The installer" builds it on `windows-latest` from the release core, installs it silently into a temporary
  folder, runs the installed shell's `--diagnostics` startup chain, and removes it again. A second step then installs 1.0.0,
  puts 1.0.1 over it, goes back to 1.0.0, and uninstalls - checking at each move that the recorded version follows, that both
  executables are in place, and that a marker written into the store is still there afterwards, which is the promise that an
  upgrade replaces the program and leaves the person's data alone.

What lands in `%LOCALAPPDATA%\Programs\Cadence`: `Cadence.exe` (the shell), `cadence-core.exe` (the Swift core), the
shell's published files, the licence, the notice and the bill of materials. The core is *not* called `cadence.exe` there:
Windows does not distinguish that from `Cadence.exe`, so it would be copied over the shell's own executable and the
installed "Cadence.exe" would be the Swift binary, which stops with `STATUS_DLL_NOT_FOUND` because the Swift runtime is not
beside it. `AppIdentity.CoreExecutable` names the same file, and the CI check fails if the two installed binaries are the
same size.

What is still open, and honestly:

- No release is signed yet: the build prints `signed: False` and the artifact is named so it cannot be mistaken for a
  signed release. Signing is wired through `-CertificatePath`/`-CertificatePassword` and a private key never enters this
  repository.
- MSIX is not built. The shell is an unpackaged WinUI 3 app today, and the packaged form is the right answer only once
  Phase 9 has proved what isolation it actually gets; the NSIS route stays for the unpackaged build either way.
- Upgrade and rollback are exercised as "install over the old files, the store is untouched" rather than as a versioned
  migration path with its own test.

What Phase 12 must deliver, from `docs/native-windows/MASTER-PLAN.md` and the master prompt:

- an MSIX package where it is compatible, and a native EXE installer where it is not (NSIS is the named route);
- per-user installation, no administrator, Start menu shortcuts, and the startup task registered on request;
- version management, upgrade migrations that never touch the store, and a rollback path;
- clean uninstallation with the option to keep the user's data;
- code-signing support that never puts a private key in the repository, a software bill of materials, and
  open-source licence attribution;
- installation, upgrade, launch, rollback and removal each verified on a clean Windows environment.

The packaging decision depends on the Phase 9 isolation prototype: a packaged app is the only route to an
OS-enforced no-network guarantee, so the package format is not a cosmetic choice.
