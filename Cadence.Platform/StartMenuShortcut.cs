using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace Cadence.Platform;

/// <summary>What happened when the app made sure its Start-menu shortcut exists.</summary>
public sealed record ShortcutResult(bool Ok, string Detail, bool AlreadyThere = false);

/// <summary>
/// The Start-menu shortcut, and the application user model id it has to carry.
///
/// An unpackaged app has no identity of its own, and Windows will not show its notifications until a shortcut with that id
/// exists in the Start menu. The installer writes one, but a build run from a folder has none, and a person can delete it - so
/// the app checks at startup and writes the shortcut itself when it is missing or carries the wrong id. That is the only
/// reason this class exists: without it, a toast fails and nothing says why.
///
/// The id is written through the shell's property store, which is how Windows itself records it; there is no registry key that
/// does the same job for a shortcut.
/// </summary>
public static class StartMenuShortcut
{
    /// <summary>The shortcut's path: the per-user Start menu, which needs no administrator.</summary>
    public static string Path
    {
        get
        {
            var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            return System.IO.Path.Combine(programs, AppIdentity.DisplayName + ".lnk");
        }
    }

    /// <summary>
    /// Makes sure the shortcut exists, points at <paramref name="target"/> and carries <paramref name="aumid"/>. Never throws:
    /// a machine where this cannot be written is a fact the caller reports, not a reason to fail startup.
    /// </summary>
    public static ShortcutResult Ensure(string target, string aumid)
    {
        if (string.IsNullOrWhiteSpace(target)) return new ShortcutResult(false, "no executable to point the shortcut at");
        if (string.IsNullOrWhiteSpace(aumid)) return new ShortcutResult(false, "no application user model id to write");
        if (!OperatingSystem.IsWindows()) return new ShortcutResult(false, "the Start menu is not available on this platform", true);

        try
        {
            var existing = ReadAumid();
            var there = File.Exists(Path);
            if (there && string.Equals(existing, aumid, StringComparison.Ordinal))
                return new ShortcutResult(true, $"already carries {aumid}", AlreadyThere: true);

            Write(target, aumid);

            // Read it back: a shortcut that was written but did not take the id would look identical from the outside.
            var written = ReadAumid();
            return string.Equals(written, aumid, StringComparison.Ordinal)
                ? new ShortcutResult(true, there ? $"updated to carry {aumid}" : $"created carrying {aumid}")
                : new ShortcutResult(false, $"the shortcut was written but reads back as {written ?? "no id"}");
        }
        catch (Exception failure) when (failure is COMException or IOException or UnauthorizedAccessException or InvalidCastException)
        {
            return new ShortcutResult(false, $"{failure.GetType().Name}: {failure.Message}");
        }
    }

    /// <summary>The id the shortcut currently carries, or null when there is none or it cannot be read.</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static string? ReadAumid()
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(Path)) return null;
        try
        {
            var store = PropertyStore(Path);
            try
            {
                var key = PropertyKey.AppUserModelId;
                if (store.GetValue(ref key, out var value) != 0) return null;
                try
                {
                    return value.vt == VariantType.LPWStr && value.pointerValue != IntPtr.Zero
                        ? Marshal.PtrToStringUni(value.pointerValue)
                        : null;
                }
                finally
                {
                    PropVariantClear(ref value);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(store);
            }
        }
        catch (Exception failure) when (failure is COMException or InvalidCastException or ArgumentException)
        {
            return null;
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void Write(string target, string aumid)
    {
        var link = (IShellLinkW)new ShellLink();
        try
        {
            link.SetPath(target);
            link.SetWorkingDirectory(System.IO.Path.GetDirectoryName(target) ?? "");
            link.SetDescription(AppIdentity.DisplayName);

            var store = (IPropertyStore)link;
            var key = PropertyKey.AppUserModelId;
            var value = new PropVariant { vt = VariantType.LPWStr, pointerValue = Marshal.StringToCoTaskMemUni(aumid) };
            try
            {
                store.SetValue(ref key, ref value);
                store.Commit();
            }
            finally
            {
                Marshal.FreeCoTaskMem(value.pointerValue);
            }

            var persist = (IPersistFile)link;
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path) ?? ".");
            persist.Save(Path, true);
        }
        finally
        {
            Marshal.ReleaseComObject(link);
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static IPropertyStore PropertyStore(string path)
    {
        var format = new PropertyKey { formatId = Guid.Empty, propertyId = 0 };
        var iid = typeof(IPropertyStore).GUID;
        var code = SHGetPropertyStoreFromParsingName(path, IntPtr.Zero, 2 /* GPS_DEFAULT */, ref iid, out var store);
        if (code != 0 || store is null) throw new COMException($"the shortcut's properties could not be read ({code})", code);
        GC.KeepAlive(format);
        return store;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHGetPropertyStoreFromParsingName(
        string path, IntPtr bindingContext, uint flags, ref Guid iid, out IPropertyStore store);

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant value);

    /// <summary>The shell's own keys, as the property system defines them.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid formatId;
        public uint propertyId;

        /// <summary>System.AppUserModel.ID: the identity Windows matches a notification against.</summary>
        public static PropertyKey AppUserModelId => new()
        {
            formatId = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),
            propertyId = 5,
        };
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct PropVariant
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr pointerValue;
    }

    private static class VariantType
    {
        public const ushort LPWStr = 31;
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder file, int maxPath, IntPtr data, uint flags);
        void GetIDList(out IntPtr list);
        void SetIDList(IntPtr list);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder name, int maxName);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder directory, int maxPath);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string directory);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder arguments, int maxPath);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string arguments);
        void GetHotkey(out short hotkey);
        void SetHotkey(short hotkey);
        void GetShowCmd(out int showCommand);
        void SetShowCmd(int showCommand);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder iconPath, int maxPath, out int index);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string iconPath, int index);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
        void Resolve(IntPtr window, uint flags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    private interface IPropertyStore
    {
        uint GetCount();
        void GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        void SetValue(ref PropertyKey key, ref PropVariant value);
        void Commit();
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        void GetClassID(out Guid classId);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string fileName, uint mode);
        void Save([MarshalAs(UnmanagedType.LPWStr)] string fileName, [MarshalAs(UnmanagedType.Bool)] bool remember);
        void SaveCompleted([MarshalAs(UnmanagedType.LPWStr)] string fileName);
        void GetCurFile([MarshalAs(UnmanagedType.LPWStr)] out string fileName);
    }
}
