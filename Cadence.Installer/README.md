# Cadence.Installer

Phase 12 owns this folder. Nothing here is a stub: the folder holds no code yet because an installer that does not
install anything would be worse than none, and the prompt's rule against placeholder work applies to packaging too.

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
