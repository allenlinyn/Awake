using Awake.Core;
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

    private readonly Icon off = Create(SessionMode.Off);
    private readonly Icon indefinite = Create(SessionMode.Indefinite);
    private readonly Icon timed = Create(SessionMode.Timed);
    private readonly Icon until = Create(SessionMode.Until);

    public Icon ForMode(SessionMode mode) => mode switch
    {
        SessionMode.Indefinite => indefinite,
        SessionMode.Timed => timed,
        SessionMode.Until => until,
        _ => off
    };

    private static Icon Create(SessionMode mode)
    {
        const int smallIconWidth = 49;
        int size = Math.Max(16, GetSystemMetricsForDpi(smallIconWidth, GetDpiForSystem()));
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.ScaleTransform(size / 32f, size / 32f);
            Color color = mode switch
            {
                SessionMode.Indefinite => Color.FromArgb(35, 105, 185),
                SessionMode.Timed => Color.FromArgb(0, 125, 117),
                SessionMode.Until => Color.FromArgb(115, 75, 180),
                _ => Color.FromArgb(95, 105, 118)
            };
            using var background = new SolidBrush(color);
            using var stroke = new Pen(Color.White, 2.2f)
                { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.FillEllipse(background, 1, 1, 30, 30);
            bool badge = mode is SessionMode.Timed or SessionMode.Until;
            var state = graphics.Save();
            if (badge)
            {
                graphics.TranslateTransform(-1, -1);
                graphics.ScaleTransform(.8f, .8f);
            }
            graphics.DrawEllipse(stroke, 11, 11, 10, 10);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4;
                graphics.DrawLine(stroke,
                    16 + 8 * (float)Math.Cos(angle), 16 + 8 * (float)Math.Sin(angle),
                    16 + 11 * (float)Math.Cos(angle), 16 + 11 * (float)Math.Sin(angle));
            }
            graphics.Restore(state);
            if (badge)
            {
                using var outline = new Pen(Color.White, 1.5f);
                using var badgeFill = new SolidBrush(Color.FromArgb(37, 47, 61));
                graphics.FillEllipse(badgeFill, 17, 17, 14, 14);
                graphics.DrawEllipse(outline, 17, 17, 14, 14);
                if (mode == SessionMode.Timed)
                {
                    graphics.DrawLine(outline, 24, 20, 24, 24);
                    graphics.DrawLine(outline, 24, 24, 27, 25);
                }
                else
                {
                    graphics.DrawRectangle(outline, 20.5f, 21, 7, 6);
                    graphics.DrawLine(outline, 21, 23, 27, 23);
                }
            }
            else if (mode == SessionMode.Off)
            {
                graphics.DrawLine(stroke, 8, 24, 24, 8);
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

    public void Dispose()
    {
        off.Dispose();
        indefinite.Dispose();
        timed.Dispose();
        until.Dispose();
    }
}
