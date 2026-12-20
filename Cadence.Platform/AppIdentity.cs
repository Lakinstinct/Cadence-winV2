namespace Cadence.Platform;

/// <summary>
/// The one place the product's names live, the way the macOS app keeps them in one file so a rename is one edit.
/// Nothing else in the shell may hard-code the folder or the executable name.
/// </summary>
public static class AppIdentity
{
    /// <summary>The display name, used in the window title, the tray tooltip and the installer.</summary>
    public const string DisplayName = "Cadence";

    /// <summary>The folder under the user's local app data. Kept short so a deep profile path still fits.</summary>
    public const string FolderName = "Cadence";

    /// <summary>The executable that carries the shell.</summary>
    public const string AppExecutable = "Cadence.exe";

    /// <summary>The core's executable, beside the app.</summary>
    /// <summary>
    /// The core's executable, which is not "cadence.exe": Windows does not tell that apart from "Cadence.exe", so the core
    /// would overwrite the shell's own executable in the install folder and the installed "Cadence.exe" would be the Swift
    /// binary, which stops with STATUS_DLL_NOT_FOUND without the Swift runtime beside it. The installer writes it under
    /// this name (<c>Cadence.Installer/cadence.nsi</c>, CORE_EXE), and the two names differ by more than case.
    /// </summary>
    public const string CoreExecutable = "cadence-core.exe";

    /// <summary>The name a crash report, a log and a mutex all use, so they cannot drift apart.</summary>
    public const string InternalName = "Cadence";
}
