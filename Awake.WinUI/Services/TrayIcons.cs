using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Awake.Modern.Services;

internal sealed class TrayIcons : IDisposable
{
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    public Icon Off { get; } = Create(false);
    public Icon Active { get; } = Create(true);

    private static Icon Create(bool active)
    {
        const int smallIconWidth = 49;
        int size = Math.Max(16, GetSystemMetricsForDpi(smallIconWidth, GetDpiForSystem()));
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.ScaleTransform(size / 32f, size / 32f);
            using var background = new SolidBrush(active ? Color.FromArgb(35, 105, 185) : Color.FromArgb(95, 105, 118));
            graphics.FillEllipse(background, 1, 1, 30, 30);
            using var stroke = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawEllipse(stroke, 11, 11, 10, 10);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4;
                graphics.DrawLine(stroke,
                    16 + 8 * (float)Math.Cos(angle), 16 + 8 * (float)Math.Sin(angle),
                    16 + 11 * (float)Math.Cos(angle), 16 + 11 * (float)Math.Sin(angle));
            }
        }
        IntPtr handle = bitmap.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally { DestroyIcon(handle); }
    }

    public void Dispose() { Off.Dispose(); Active.Dispose(); }
}
