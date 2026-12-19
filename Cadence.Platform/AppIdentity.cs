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
    public const string CoreExecutable = "cadence.exe";

    /// <summary>The name a crash report, a log and a mutex all use, so they cannot drift apart.</summary>
    public const string InternalName = "Cadence";
}
