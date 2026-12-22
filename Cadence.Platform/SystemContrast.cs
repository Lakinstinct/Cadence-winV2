using System.Runtime.InteropServices;

namespace Cadence.Platform;

/// <summary>
/// Whether Windows is in a high-contrast theme. The mark has a heavier bar for that theme, and a heavier bar nobody chooses is
/// a drawing with no user, so this is the fact that chooses it.
///
/// Read through <c>SystemParametersInfo</c> rather than the WinRT accessibility object, because this library is compiled
/// without the WinRT projections and a fact about the shell belongs here rather than in the app.
/// </summary>
public static class SystemContrast
{
    private const uint SPI_GETHIGHCONTRAST = 0x0042;
    private const uint HCF_HIGHCONTRASTON = 0x0001;

    /// <summary>True when a high-contrast theme is on. A call that fails reads as false, which draws the ordinary bar.</summary>
    public static bool HighContrast
    {
        get
        {
            var info = new HIGHCONTRAST { cbSize = (uint)Marshal.SizeOf<HIGHCONTRAST>() };
            if (!SystemParametersInfo(SPI_GETHIGHCONTRAST, info.cbSize, ref info, 0)) return false;
            return (info.dwFlags & HCF_HIGHCONTRASTON) != 0;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HIGHCONTRAST
    {
        public uint cbSize;
        public uint dwFlags;
        public IntPtr lpszDefaultScheme;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint param, ref HIGHCONTRAST info, uint winIni);
}
