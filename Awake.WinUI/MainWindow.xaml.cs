using Awake.Core;
using Awake.Modern.Services;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using Windows.Graphics;
using System.Runtime.InteropServices;

namespace Awake.Modern;

public sealed partial class MainWindow : Window
{
    private readonly PowerController power = new();
    private readonly DispatcherQueueTimer timer;
    private TrayService? tray;
    private TrayMenuWindow? trayMenu;
    private AwakeSession session = AwakeSession.Off();
    private SessionMode draft = SessionMode.Off;
    private TimeSpan? initialRemaining;
    private bool locked = SessionLock.IsLocked();
    private bool initialized;
    private bool exiting;
    private bool cleaned;
    private bool appearanceReady;
    private bool startupReady;
    private AppearancePreferences appearance = new();

    public MainWindow()
    {
        appearance = AppearancePreferences.Load();
        Strings.SetLanguage(appearance.Language);
        InitializeComponent();
#if DEBUG
        var previewMenu = new Microsoft.UI.Xaml.Input.KeyboardAccelerator
        {
            Key = Windows.System.VirtualKey.M,
            Modifiers = Windows.System.VirtualKeyModifiers.Control | Windows.System.VirtualKeyModifiers.Shift
        };
        previewMenu.Invoked += (_, args) =>
        {
            if (GetCursorPos(out var point)) ShowTrayMenu(point.X, point.Y);
            args.Handled = true;
        };
        Root.KeyboardAccelerators.Add(previewMenu);
#endif
#if DEBUG
        Title = Strings.Get("DebugTitle");
#else
        Title = "Awake";
#endif
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBarDragRegion);
        MaterialCombo.SelectedIndex = (int)appearance.Material;
        ToneCombo.SelectedIndex = (int)appearance.Tone;
        LanguageCombo.SelectedIndex = (int)appearance.Language;
        ApplyAppearance();
        appearanceReady = true;
        try
        {
            StartupToggle.IsOn = StartupRegistration.IsEnabled();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            SettingsMessageBar.Title = Strings.Get("StartupReadError");
            SettingsMessageBar.Message = Strings.Get("StartupErrorDetail");
            SettingsMessageBar.IsOpen = true;
        }
        startupReady = true;
        MainNavigation.SelectedItem = PowerNavigationItem;
        Root.ActualThemeChanged += (_, _) => UpdateCaptionColors();
        Root.Loaded += (_, _) => UpdateCaptionColors();
        ResizeForDpi();
        AppWindow.Closing += (_, args) =>
        {
            if (exiting) return;
            args.Cancel = true;
            AppWindow.Hide();
        };
        Closed += (_, _) => Cleanup();
        var tomorrow = DateTimeOffset.Now.AddHours(1);
        EndDate.Date = tomorrow;
        EndTime.Time = tomorrow.TimeOfDay;
        timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += (_, _) => Tick();
        timer.Start();
        tray = new TrayService(
            () => Post(ShowWindow),
            (x, y) => Post(() => ShowTrayMenu(x, y)));
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        initialized = true;
        RenderDraft();
        RenderStatus();
        UpdateTray();
    }

    public void ShowWindow()
    {
        if (exiting) return;
        AppWindow.Show();
        Activate();
    }

    private void ShowTrayMenu(int x, int y)
    {
        trayMenu?.Dismiss();
        var popup = new TrayMenuWindow(session.Mode, initialRemaining, DisplayToggle.IsOn, Root.RequestedTheme, command =>
        {
            switch (command)
            {
                case TrayCommand.Open: ShowWindow(); break;
                case TrayCommand.Off: ApplyFromTray(AwakeSession.Off()); break;
                case TrayCommand.Indefinite: ApplyFromTray(AwakeSession.Indefinite()); break;
                case TrayCommand.Timed30: ApplyFromTray(AwakeSession.Timed(TimeSpan.FromMinutes(30))); break;
                case TrayCommand.Timed60: ApplyFromTray(AwakeSession.Timed(TimeSpan.FromMinutes(60))); break;
                case TrayCommand.Timed120: ApplyFromTray(AwakeSession.Timed(TimeSpan.FromMinutes(120))); break;
                case TrayCommand.Display: DisplayToggle.IsOn = !DisplayToggle.IsOn; break;
                case TrayCommand.Exit: ExitApplication(); break;
            }
        });
        trayMenu = popup;
        popup.Closed += (_, _) => { if (trayMenu == popup) trayMenu = null; };
        popup.ShowAt(x, y);
    }

    private void Appearance_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!appearanceReady || MaterialCombo.SelectedIndex < 0 || ToneCombo.SelectedIndex < 0) return;
        appearance = appearance with { Material = (BackdropMaterial)MaterialCombo.SelectedIndex, Tone = (ColorTone)ToneCombo.SelectedIndex };
        ApplyAppearance();
        SaveAppearance();
    }

    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        bool showSettings = args.SelectedItemContainer?.Tag as string == "Settings";
        ContentScroll.Visibility = showSettings ? Visibility.Collapsed : Visibility.Visible;
        SettingsScroll.Visibility = showSettings ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Startup_Toggled(object sender, RoutedEventArgs e)
    {
        if (!startupReady) return;
        try
        {
            StartupRegistration.SetEnabled(StartupToggle.IsOn);
            SettingsMessageBar.IsOpen = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            startupReady = false;
            StartupToggle.IsOn = !StartupToggle.IsOn;
            startupReady = true;
            SettingsMessageBar.Title = Strings.Get("StartupSaveError");
            SettingsMessageBar.Message = Strings.Get("StartupErrorDetail");
            SettingsMessageBar.IsOpen = true;
        }
    }

    private void Language_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!appearanceReady || LanguageCombo.SelectedIndex < 0) return;
        appearanceReady = false;
        appearance = appearance with { Language = (AppLanguage)LanguageCombo.SelectedIndex };
        Strings.SetLanguage(appearance.Language);
        Loc.Refresh();
        // WinUI caches the selected item's presentation in the closed ComboBox.
        MaterialCombo.SelectedIndex = -1;
        MaterialCombo.SelectedIndex = (int)appearance.Material;
        ToneCombo.SelectedIndex = -1;
        ToneCombo.SelectedIndex = (int)appearance.Tone;
        RenderDraft();
        RenderStatus();
        UpdateTray();
        trayMenu?.Dismiss();
#if DEBUG
        Title = Strings.Get("DebugTitle");
#endif
        appearanceReady = true;
        SaveAppearance();
    }

    private void SaveAppearance()
    {
        if (!appearance.Save())
        {
            SettingsMessageBar.Title = Strings.Get("SaveError");
            SettingsMessageBar.Message = Strings.Get("SaveErrorDetail");
            SettingsMessageBar.IsOpen = true;
        }
    }

    private void ApplyAppearance()
    {
        Root.RequestedTheme = appearance.Tone switch
        {
            ColorTone.Light => ElementTheme.Light,
            ColorTone.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };
        try
        {
            SystemBackdrop = appearance.Material switch
            {
                BackdropMaterial.Mica => new MicaBackdrop { Kind = MicaKind.Base },
                BackdropMaterial.MicaAlt => new MicaBackdrop { Kind = MicaKind.BaseAlt },
                BackdropMaterial.Acrylic => new DesktopAcrylicBackdrop(),
                _ => null
            };
            SolidBackground.Visibility = appearance.Material == BackdropMaterial.Solid ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(ex);
            SystemBackdrop = null;
            SolidBackground.Visibility = Visibility.Visible;
        }
    }

    private void UpdateCaptionColors()
    {
        bool light = Root.ActualTheme == ElementTheme.Light;
        var foreground = light ? Windows.UI.Color.FromArgb(255, 25, 25, 25) : Windows.UI.Color.FromArgb(255, 245, 245, 245);
        var inactive = light ? Windows.UI.Color.FromArgb(255, 110, 110, 110) : Windows.UI.Color.FromArgb(255, 165, 165, 165);
        var hover = light ? Windows.UI.Color.FromArgb(24, 0, 0, 0) : Windows.UI.Color.FromArgb(32, 255, 255, 255);
        var pressed = light ? Windows.UI.Color.FromArgb(40, 0, 0, 0) : Windows.UI.Color.FromArgb(52, 255, 255, 255);
        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonForegroundColor = foreground;
        titleBar.ButtonInactiveForegroundColor = inactive;
        titleBar.ButtonHoverForegroundColor = foreground;
        titleBar.ButtonPressedForegroundColor = foreground;
        titleBar.ButtonHoverBackgroundColor = hover;
        titleBar.ButtonPressedBackgroundColor = pressed;
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);

#if DEBUG
    [StructLayout(LayoutKind.Sequential)]
    private struct CursorPoint { public int X, Y; }
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out CursorPoint point);
#endif

    private void ResizeForDpi()
    {
        IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        uint dpi = GetDpiForWindow(hwnd);
        double scale = (dpi == 0 ? 96 : dpi) / 96.0;
        var work = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(
            AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea;
        int width = Math.Min((int)Math.Round(920 * scale), Math.Max(1, work.Width - (int)(32 * scale)));
        int height = Math.Min((int)Math.Round(800 * scale), Math.Max(1, work.Height - (int)(32 * scale)));
        AppWindow.Resize(new SizeInt32(width, height));
    }

    private void ContentScroll_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        double width = Math.Max(1, Math.Min(820, e.NewSize.Width - 56));
        PowerContent.Width = width;
        SettingsContent.Width = width;
    }

    private void Post(Action action)
    {
        DispatcherQueue.TryEnqueue(() => { if (!exiting) action(); });
    }

    private void Mode_Click(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleButton { Tag: string tag } && Enum.TryParse(tag, out SessionMode mode))
        {
            draft = mode;
            RenderDraft();
        }
    }

    private void RenderDraft()
    {
        OffMode.IsChecked = draft == SessionMode.Off;
        IndefiniteMode.IsChecked = draft == SessionMode.Indefinite;
        TimedMode.IsChecked = draft == SessionMode.Timed;
        UntilMode.IsChecked = draft == SessionMode.Until;
        TimedOptions.Visibility = draft == SessionMode.Timed ? Visibility.Visible : Visibility.Collapsed;
        UntilOptions.Visibility = draft == SessionMode.Until ? Visibility.Visible : Visibility.Collapsed;
        ApplyButton.Content = Strings.Get(draft == SessionMode.Off ? "TurnOff" : "Apply");
        ApplyButton.IsEnabled = draft != SessionMode.Off || session.IsActive;
    }

    private void Preset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && double.TryParse(tag, out double minutes)) MinutesBox.Value = minutes;
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AwakeSession next;
            switch (draft)
            {
                case SessionMode.Indefinite:
                    next = AwakeSession.Indefinite();
                    break;
                case SessionMode.Timed:
                    double minutes = MinutesBox.Value;
                    if (!double.IsFinite(minutes) || minutes < 1 || minutes > 10080 || minutes != Math.Truncate(minutes))
                    {
                        Warn(Strings.Get("DurationError"));
                        return;
                    }
                    next = AwakeSession.Timed(TimeSpan.FromMinutes(minutes));
                    break;
                case SessionMode.Until:
                    var date = EndDate.Date.Date + EndTime.Time;
                    if (TimeZoneInfo.Local.IsInvalidTime(date))
                    {
                        Warn(Strings.Get("TimeError"));
                        return;
                    }
                    next = AwakeSession.Until(new DateTimeOffset(date));
                    break;
                default:
                    next = AwakeSession.Off();
                    break;
            }
            if (SetSession(next)) MessageBar.IsOpen = false;
        }
        catch (ArgumentOutOfRangeException) { Warn(Strings.Get("FutureError")); }
    }

    private void Stop_Click(object sender, RoutedEventArgs e) => ApplyFromTray(AwakeSession.Off());

    private void Display_Toggled(object sender, RoutedEventArgs e)
    {
        if (!initialized) return;
        if (session.IsActive && !ApplyPower(true, DisplayToggle.IsOn))
        {
            initialized = false;
            DisplayToggle.IsOn = !DisplayToggle.IsOn;
            initialized = true;
        }
        UpdateTray();
    }

    private bool SetSession(AwakeSession next)
    {
        if (!ApplyPower(next.IsActive, DisplayToggle.IsOn)) return false;
        session = next;
        initialRemaining = next.Remaining;
        RenderDraft();
        RenderStatus();
        UpdateTray();
        return true;
    }

    private void ApplyFromTray(AwakeSession next)
    {
        if (!SetSession(next)) return;
        draft = next.Mode;
        RenderDraft();
    }

    private bool ApplyPower(bool active, bool display)
    {
        try
        {
            if (power.Apply(active, display, locked)) return true;
        }
        catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }
        Warn(Strings.Get("PowerError"));
        return false;
    }

    private void Warn(string message)
    {
        MessageBar.Title = Strings.Get("ApplyError");
        MessageBar.Message = message;
        MessageBar.IsOpen = true;
        if (!AppWindow.IsVisible && !exiting) ShowWindow();
    }

    private static string RemainingText(TimeSpan remaining)
    {
        long seconds = (long)Math.Ceiling(remaining.TotalSeconds);
        return $"{seconds / 3600:D2}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
    }

    private void RenderStatus()
    {
        StatusTitle.Text = session.Mode switch
        {
            SessionMode.Indefinite => Strings.Get("IndefiniteStatus"),
            SessionMode.Timed => Strings.Get("TimedStatus"),
            SessionMode.Until => Strings.Get("UntilStatus"),
            _ => Strings.Get("SystemPlan")
        };
        var remaining = session.Remaining;
        StatusDetail.Text = remaining is { } time ? Strings.Format("Remaining", RemainingText(time)) :
            Strings.Get(session.IsActive ? "UntilStoppedStatus" : "OffStatus");
        StopButton.Visibility = session.IsActive ? Visibility.Visible : Visibility.Collapsed;
        StatusIconBackground.Background = new SolidColorBrush(session.IsActive
            ? Windows.UI.Color.FromArgb(55, 38, 131, 220)
            : Windows.UI.Color.FromArgb(35, 128, 128, 128));
        RemainingProgress.Visibility = remaining.HasValue ? Visibility.Visible : Visibility.Collapsed;
        if (remaining is { } left && initialRemaining is { TotalSeconds: > 0 } total)
            RemainingProgress.Value = Math.Clamp(left.TotalSeconds / total.TotalSeconds * 100, 0, 100);
    }

    private void UpdateTray()
    {
        string status = session.Mode switch
        {
            SessionMode.Indefinite => "IndefiniteStatus",
            SessionMode.Timed => "TimedStatus",
            SessionMode.Until => "UntilStatus",
            _ => "Inactive"
        };
        tray?.Update(session.Mode, DisplayToggle.IsOn, Strings.Get(status));
    }

    private void Tick()
    {
        if (session.IsExpired)
        {
            if (SetSession(AwakeSession.Off()) && draft is SessionMode.Timed or SessionMode.Until)
            {
                draft = SessionMode.Off;
                RenderDraft();
            }
        }
        else if (session.Remaining.HasValue) RenderStatus();
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs args)
    {
        if (args.Reason is not (SessionSwitchReason.SessionLock or SessionSwitchReason.SessionUnlock)) return;
        Post(() =>
        {
            locked = args.Reason == SessionSwitchReason.SessionLock;
            if (session.IsExpired) Tick();
            else if (session.IsActive) ApplyPower(true, DisplayToggle.IsOn);
        });
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs args)
    {
        if (args.Mode is not (PowerModes.Resume or PowerModes.StatusChange)) return;
        Post(() =>
        {
            if (session.IsExpired) Tick();
            else if (session.IsActive) ApplyPower(true, DisplayToggle.IsOn);
        });
    }

    private void ExitApplication()
    {
        exiting = true;
        Cleanup();
        Close();
        ((App)Application.Current).ExitApp();
    }

    private void Cleanup()
    {
        if (cleaned) return;
        cleaned = true;
        timer.Stop();
        SystemEvents.SessionSwitch -= OnSessionSwitch;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        trayMenu?.Dismiss();
        tray?.Dispose();
        power.Dispose();
    }
}
