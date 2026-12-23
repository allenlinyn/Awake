using Awake.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Windowing;
using System.Runtime.InteropServices;
using Windows.Graphics;
using Windows.System;

namespace Awake.Modern;

internal enum TrayCommand { Open, Off, Indefinite, Timed30, Timed60, Timed120, Display, Exit }

public sealed partial class TrayMenuWindow : Window
{
    private readonly Action<TrayCommand> execute;
    private bool activated;
    private bool closing;

    internal TrayMenuWindow(SessionMode mode, TimeSpan? initialDuration, bool display, ElementTheme theme, Action<TrayCommand> execute)
    {
        this.execute = execute;
        InitializeComponent();
        Title = Strings.Get("TrayMenu");
        MenuRoot.RequestedTheme = theme;
        SystemBackdrop = new DesktopAcrylicBackdrop();
        var presenter = (OverlappedPresenter)AppWindow.Presenter;
        presenter.SetBorderAndTitleBar(true, false);
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        AppWindow.IsShownInSwitchers = false;
        MenuStatus.Text = mode switch
        {
            SessionMode.Off => Strings.Get("Inactive"),
            SessionMode.Timed => Strings.Get("TimedMenu"),
            SessionMode.Until => Strings.Get("UntilMenu"),
            _ => Strings.Get("Active")
        };
        OffCheck.Visibility = mode == SessionMode.Off ? Visibility.Visible : Visibility.Collapsed;
        IndefiniteCheck.Visibility = mode == SessionMode.Indefinite ? Visibility.Visible : Visibility.Collapsed;
        Timed30Check.Visibility = IsPreset(30) ? Visibility.Visible : Visibility.Collapsed;
        Timed60Check.Visibility = IsPreset(60) ? Visibility.Visible : Visibility.Collapsed;
        Timed120Check.Visibility = IsPreset(120) ? Visibility.Visible : Visibility.Collapsed;
        DisplayCheck.Visibility = display ? Visibility.Visible : Visibility.Collapsed;
        int corner = 3; // DWMWCP_ROUNDSMALL
        _ = DwmSetWindowAttribute(WinRT.Interop.WindowNative.GetWindowHandle(this), 33, ref corner, sizeof(int));
        Activated += (_, args) =>
        {
            if (args.WindowActivationState == WindowActivationState.Deactivated)
            {
                if (activated) Dismiss();
            }
            else activated = true;
        };

        bool IsPreset(int minutes) => mode == SessionMode.Timed && initialDuration is { } duration &&
            Math.Abs((duration - TimeSpan.FromMinutes(minutes)).TotalSeconds) < 1;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(Point point, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    internal void ShowAt(int x, int y)
    {
        var monitor = MonitorFromPoint(new Point { X = x, Y = y }, 2);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        bool hasWorkArea = GetMonitorInfo(monitor, ref info);
        AppWindow.Move(new PointInt32(x, y));
        uint dpi = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
        double scale = (dpi == 0 ? 96 : dpi) / 96.0;
        int width = (int)Math.Round(280 * scale);
        int height = (int)Math.Round(368 * scale);
        int gap = (int)Math.Round(6 * scale);
        int left = x, top = y - height - gap;
        if (hasWorkArea)
        {
            var work = info.Work;
            width = Math.Min(width, Math.Max(1, work.Right - work.Left));
            height = Math.Min(height, Math.Max(1, work.Bottom - work.Top));
            left = x + width > work.Right ? x - width : x;
            top = y > (work.Top + work.Bottom) / 2 ? y - height - gap : y + gap;
            left = Math.Clamp(left, work.Left, work.Right - width);
            top = Math.Clamp(top, work.Top, work.Bottom - height);
        }
        AppWindow.Resize(new SizeInt32(width, height));
        AppWindow.Move(new PointInt32(left, top));
        Activate();
        _ = SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(this));
        DispatcherQueue.TryEnqueue(() => OpenButton.Focus(FocusState.Programmatic));
    }

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && Enum.TryParse(tag, out TrayCommand command))
        {
            Dismiss();
            execute(command);
        }
    }

    private void MenuRoot_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Escape) { e.Handled = true; Dismiss(); return; }
        if (e.Key is not (VirtualKey.Up or VirtualKey.Down or VirtualKey.Home or VirtualKey.End)) return;
        Button[] buttons = [OpenButton, OffButton, IndefiniteButton, Timed30Button, Timed60Button, Timed120Button, DisplayButton, ExitButton];
        int current = Array.IndexOf(buttons, FocusManager.GetFocusedElement(MenuRoot.XamlRoot) as Button);
        int next = e.Key switch
        {
            VirtualKey.Home => 0,
            VirtualKey.End => buttons.Length - 1,
            VirtualKey.Up => (current - 1 + buttons.Length) % buttons.Length,
            _ => (current + 1) % buttons.Length
        };
        buttons[next].Focus(FocusState.Keyboard);
        e.Handled = true;
    }

    internal void Dismiss()
    {
        if (closing) return;
        closing = true;
        Close();
    }
}
