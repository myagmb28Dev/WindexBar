using System.Runtime.InteropServices;

namespace WindexBar.Windows.UI;

internal sealed class MiniWindowFrame
{
    private int? _normalStyle;
    public void Capture(IntPtr window) => _normalStyle ??= GetWindowLong(window, -16);

    public void Apply(IntPtr window, bool mini)
    {
        const int styleIndex = -16;
        const int frameStyles = 0x00C00000 | 0x00040000 | 0x00080000;
        if (mini)
        {
            _normalStyle ??= GetWindowLong(window, styleIndex);
            SetWindowLong(window, styleIndex, GetWindowLong(window, styleIndex) & ~frameStyles);
            var margins = new Margins();
            _ = DwmExtendFrameIntoClientArea(window, ref margins);
        }
        else if (_normalStyle is { } style)
        {
            SetWindowLong(window, styleIndex, style);
            _normalStyle = null;
        }
        // Recalculate the non-client area after changing the native frame styles.
        SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, 0x0020 | 0x0001 | 0x0002 | 0x0004 | 0x0010);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins { public int Left, Right, Top, Bottom; }
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);
}
