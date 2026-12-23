using Cadence.DesignSystem.Proof;

namespace Cadence.UI.Screens.Proof;

/// <summary>The platform clipboard, behind the seam the codes card is given so a test can hold a clipboard instead.</summary>
public sealed class WindowsClipboard : IClipboard
{
    public void SetText(string text)
    {
        var package = new Windows.ApplicationModel.DataTransfer.DataPackage();
        package.SetText(text);
        Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(package);
    }
}
