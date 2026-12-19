/// The one place the app's name lives. Change these values to rename the Windows app; nothing else hard-codes them.
/// (The repository name and the Swift package/target names are separate and are renamed with `scripts/rename.ps1`
/// once that exists; see docs/PORTING.md.)
public enum AppIdentity {
    /// Shown in the UI, toasts and the tray tooltip.
    public static let displayName = "Cadence for Windows"
    /// Folder name under %LOCALAPPDATA%.
    public static let dataFolderName = "CadenceWin"
    /// Name of the command line tool, without extension.
    public static let executableName = "cadence"
    /// Registry/Startup entry and Task Scheduler folder name.
    public static let startupEntryName = "CadenceWin"
}
