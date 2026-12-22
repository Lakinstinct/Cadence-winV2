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

## What a signing certificate changes, and what the unsigned installer warns about

Asked for on 22 December, and worth writing down because "we will sign it later" hides a real difference in what a person
sees. Two separate things are often spoken of as one: what a signature *is*, and what SmartScreen *decides*.

What the signature changes, mechanically:

- The installer is Authenticode-signed with `signtool sign /fd SHA256 /tr <timestamp>` (already wired in `build.ps1` when
  `-CertificatePath` is passed). Windows then reads the publisher from the certificate's subject and shows that name, not
  "Unknown publisher", in the UAC/SmartScreen dialog and in the file's Properties, Digital Signatures tab.
- `signtool verify /pa` passes, which is the check `build.ps1` already runs after signing: a tampered or truncated file fails
  it, so the signature is also an integrity check over the bytes the person downloaded.
- Timestamping (`/tr` against a public TSA) keeps the signature valid after the certificate expires, so an installer built
  today still verifies in two years. Without it, signing is a lease that runs out.
- It changes nothing else: the install is per-user, needs no administrator, and writes the same files either way. A signature
  is not a permission and not a sandbox.

What it does *not* guarantee: SmartScreen reputation. An unsigned binary downloaded from the internet triggers
"Windows protected your PC - Microsoft Defender SmartScreen prevented an unrecognized app from starting", with the publisher
line reading "Unknown publisher". Signing replaces that publisher line with the real name, but reputation is per certificate
and per binary and builds up with downloads; a brand-new signed binary can still be held behind "More info, Run anyway".
Microsoft's own policy on how reputation accrues has changed more than once (EV certificates used to carry immediate
reputation; since 2023 Microsoft treats OV and EV the same for this), so the only honest way to state what a given build shows
is to run it on a clean machine and record the wording. That is step 22 of `docs/native-windows/REAL-DESKTOP-PROOF.md`.

The uninstaller is a separate file: NSIS writes `Uninstall.exe` at install time, so it is not covered by the installer's
signature unless the installer signs it during installation, which needs the private key on the person's machine. A per-user
app should not do that. The consequence, stated plainly: removing Cadence can show an unknown-publisher prompt even when the
installer was signed.

What the unsigned installer shows today, in the order a person meets it:

1. In a browser, a download warning: Chrome and Edge both warn about a file that is not commonly downloaded, naming the file
   and offering Keep/Discard. The wording changes between browser versions.
2. On first run, SmartScreen: "Windows protected your PC", publisher "Unknown publisher", with "More info" revealing
   "Run anyway".
3. In the file's Properties there is no Digital Signatures tab, and the Add/Remove Programs entry carries no publisher.
4. The install itself is unaffected: no administrator prompt, no UAC, and everything the README above describes still works.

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
