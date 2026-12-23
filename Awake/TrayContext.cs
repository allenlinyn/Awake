using Awake.Core;
using Microsoft.Win32;

namespace Awake;

internal sealed class TrayContext : ApplicationContext
{
    private readonly PowerController power = new();
    private readonly TrayIcons icons = new();
    private readonly Control dispatcher = new();
    private readonly NotifyIcon tray = new();
    private readonly ContextMenuStrip menu = new();
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 1000 };
    private readonly ToolStripMenuItem status = new() { Enabled = false };
    private readonly ToolStripMenuItem display = new("保持屏幕常亮") { CheckOnClick = true };
    private readonly ToolStripMenuItem off = new("关闭保活");
    private readonly ToolStripMenuItem indefinite = new("无限保活");
    private AwakeSession session = AwakeSession.Off();
    private bool locked = SessionLock.IsLocked();
    private bool disposed;

    public TrayContext()
    {
        // Create the handle on the UI thread for marshaling Windows events.
        _ = dispatcher.Handle;
        menu.Items.Add(status);
        menu.Items.Add(new ToolStripSeparator());
        off.Click += (_, _) => ChangeSession(AwakeSession.Off());
        indefinite.Click += (_, _) => ChangeSession(AwakeSession.Indefinite());
        menu.Items.Add(off);
        menu.Items.Add(indefinite);
        var timed = new ToolStripMenuItem("定时保活");
        foreach (int minutes in new[] { 30, 60, 120 })
        {
            timed.DropDownItems.Add($"{minutes} 分钟", null, (_, _) => ChangeSession(AwakeSession.Timed(TimeSpan.FromMinutes(minutes))));
        }
        timed.DropDownItems.Add("自定义时长…", null, (_, _) => ChooseTime(false));
        menu.Items.Add(timed);
        menu.Items.Add("保活至指定时间…", null, (_, _) => ChooseTime(true));
        menu.Items.Add(new ToolStripSeparator());
        display.Click += (_, _) =>
        {
            if (session.IsActive && !ApplyPower(true, display.Checked)) display.Checked = !display.Checked;
            RefreshStatus();
        };
        menu.Items.Add(display);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitThread());
        tray.Icon = icons.Off;
        tray.ContextMenuStrip = menu;
        RefreshStatus();
        tray.Visible = true;
        timer.Tick += (_, _) => CheckExpiration();
        timer.Start();
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    private void ChooseTime(bool until)
    {
        using var dialog = new TimeDialog(until);
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            ChangeSession(until ? AwakeSession.Until(dialog.Deadline) : AwakeSession.Timed(TimeSpan.FromMinutes(dialog.Minutes)));
        }
        catch (ArgumentOutOfRangeException)
        {
            MessageBox.Show("请选择未来的时间。", "Awake", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void ChangeSession(AwakeSession next)
    {
        if (!ApplyPower(next.IsActive, display.Checked)) return;
        session = next;
        RefreshStatus();
    }

    private bool ApplyPower(bool active, bool keepDisplay)
    {
        try
        {
            if (power.Apply(active, keepDisplay, locked)) return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine(ex);
        }
        tray.ShowBalloonTip(4000, "Awake", "Windows 未能更新电源请求。", ToolTipIcon.Warning);
        return false;
    }

    private void CheckExpiration()
    {
        if (session.IsExpired) ChangeSession(AwakeSession.Off());
        else RefreshStatus();
    }

    private void RefreshStatus()
    {
        string description = session.Mode switch
        {
            SessionMode.Off => "已关闭",
            SessionMode.Indefinite => "无限保活",
            SessionMode.Timed => $"定时保活 · {FormatRemaining(session.Remaining!.Value)}",
            SessionMode.Until => $"保活至指定时间 · {FormatRemaining(session.Remaining!.Value)}",
            _ => "已关闭"
        };
        status.Text = description;
        off.Checked = session.Mode == SessionMode.Off;
        indefinite.Checked = session.Mode == SessionMode.Indefinite;
        tray.Icon = session.IsActive ? icons.Active : icons.Off;
        tray.Text = $"Awake · {description}";
    }

    private static string FormatRemaining(TimeSpan remaining)
    {
        long seconds = (long)Math.Ceiling(remaining.TotalSeconds);
        return $"{seconds / 3600:D2}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
    }

    private void Post(Action action)
    {
        if (disposed) return;
        try { dispatcher.BeginInvoke(new Action(() => { if (!disposed) action(); })); }
        catch (InvalidOperationException) { /* The UI is closing. */ }
    }

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is not (SessionSwitchReason.SessionLock or SessionSwitchReason.SessionUnlock)) return;
        Post(() =>
        {
            locked = e.Reason == SessionSwitchReason.SessionLock;
            if (session.IsExpired) ChangeSession(AwakeSession.Off());
            else if (session.IsActive) ApplyPower(true, display.Checked);
        });
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode is not (PowerModes.Resume or PowerModes.StatusChange)) return;
        Post(() =>
        {
            if (session.IsExpired) ChangeSession(AwakeSession.Off());
            else if (session.IsActive) ApplyPower(true, display.Checked);
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !disposed)
        {
            disposed = true;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            timer.Dispose();
            tray.Visible = false;
            tray.Dispose();
            icons.Dispose();
            menu.Dispose();
            dispatcher.Dispose();
            power.Dispose();
        }
        base.Dispose(disposing);
    }
}
