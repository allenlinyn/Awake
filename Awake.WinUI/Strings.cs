using System.Collections.Generic;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Awake.Modern;

internal enum AppLanguage { System, SimplifiedChinese, TraditionalChinese, English }

internal static class Strings
{
    private static AppLanguage language = AppLanguage.English;
    private static readonly Dictionary<string, (string En, string Hans, string Hant)> Text = new()
    {
        ["PowerTitle"] = ("Power keep-awake", "电源保活", "電源保持喚醒"),
        ["PowerNavigation"] = ("Power", "电源", "電源"),
        ["Settings"] = ("Settings", "设置", "設定"),
        ["SettingsDescription"] = ("Configure startup and appearance preferences.", "配置开机启动和外观选项。", "設定開機啟動與外觀選項。"),
        ["PowerDescription"] = ("Keep your PC running when needed and restore normal power behavior anytime.", "在需要时保持电脑运行，随时恢复正常电源行为。", "在需要時保持電腦運作，隨時恢復正常電源行為。"),
        ["CurrentStatus"] = ("Current status", "当前状态", "目前狀態"),
        ["SystemPlan"] = ("Follow power plan", "遵循电源计划", "遵循電源計畫"),
        ["OffStatus"] = ("Keep-awake is off", "保活已关闭", "保持喚醒已關閉"),
        ["Stop"] = ("Stop", "停止保活", "停止保持喚醒"),
        ["ModeTitle"] = ("Select mode", "选择模式", "選擇模式"),
        ["Off"] = ("Off", "关闭", "關閉"),
        ["UsePlan"] = ("Use system power plan", "使用系统电源计划", "使用系統電源計畫"),
        ["Indefinite"] = ("Indefinite", "无限保活", "無限保持喚醒"),
        ["UntilStopped"] = ("Until stopped manually", "手动停止时结束", "手動停止時結束"),
        ["Timed"] = ("Timed", "定时保活", "定時保持喚醒"),
        ["ByDuration"] = ("End after a duration", "按时长自动结束", "依時長自動結束"),
        ["Until"] = ("Until a time", "指定时间", "指定時間"),
        ["AtSelectedTime"] = ("End at the selected time", "在选定时间结束", "在選定時間結束"),
        ["MinutesLabel"] = ("Duration (minutes)", "保活时长（分钟）", "保持喚醒時長（分鐘）"),
        ["Minutes30"] = ("30 min", "30 分钟", "30 分鐘"),
        ["Hour1"] = ("1 hour", "1 小时", "1 小時"),
        ["Hours2"] = ("2 hours", "2 小时", "2 小時"),
        ["EndDate"] = ("End date and time", "结束日期和时间", "結束日期和時間"),
        ["Display"] = ("Keep display on", "保持屏幕常亮", "保持螢幕亮起"),
        ["DisplayDescription"] = ("Display requests pause while locked and resume after unlocking.", "锁屏时暂停屏幕常亮请求，解锁后恢复。", "鎖定時暫停螢幕亮起要求，解鎖後恢復。"),
        ["Appearance"] = ("Appearance", "外观", "外觀"),
        ["Startup"] = ("Startup", "开机启动", "開機啟動"),
        ["StartupEnabled"] = ("Start Awake when I sign in", "登录 Windows 时启动 Awake", "登入 Windows 時啟動 Awake"),
        ["StartupDescription"] = ("Starts Awake in the system tray for this Windows user.", "登录此 Windows 账户时在系统托盘中启动 Awake。", "登入此 Windows 帳戶時在系統匣中啟動 Awake。"),
        ["Material"] = ("Background material", "背景材质", "背景材質"),
        ["MaterialDescription"] = ("Choose the window background effect", "选择窗口背景的视觉效果", "選擇視窗背景的視覺效果"),
        ["Acrylic"] = ("Acrylic (translucent)", "亚克力（半透明）", "壓克力（半透明）"),
        ["Solid"] = ("Solid color", "纯色", "純色"),
        ["Tone"] = ("Color theme", "背景色调", "背景色調"),
        ["ToneDescription"] = ("Also changes the theme of window controls", "同时影响窗口内的控件主题", "同時影響視窗內的控制項主題"),
        ["System"] = ("Follow system", "跟随系统", "跟隨系統"),
        ["Light"] = ("Light", "浅色", "淺色"),
        ["Dark"] = ("Dark", "深色", "深色"),
        ["Language"] = ("Language", "语言", "語言"),
        ["LanguageDescription"] = ("Choose the application language", "选择应用显示语言", "選擇應用程式顯示語言"),
        ["TrayHint"] = ("Closing the window keeps Awake in the system tray.", "关闭窗口后，Awake 会继续在系统托盘运行。", "關閉視窗後，Awake 會繼續在系統匣執行。"),
        ["Apply"] = ("Apply mode", "应用模式", "套用模式"),
        ["TurnOff"] = ("Turn off", "关闭保活", "關閉保持喚醒"),
        ["IndefiniteStatus"] = ("Keeping awake indefinitely", "无限保活中", "無限保持喚醒中"),
        ["TimedStatus"] = ("Timed keep-awake", "定时保活中", "定時保持喚醒中"),
        ["UntilStatus"] = ("Keeping awake until a time", "保活至指定时间", "保持喚醒至指定時間"),
        ["Remaining"] = ("Remaining {0}", "剩余 {0}", "剩餘 {0}"),
        ["UntilStoppedStatus"] = ("Running until stopped", "持续运行，直到手动停止", "持續執行，直到手動停止"),
        ["Active"] = ("Active", "保活中", "保持喚醒中"),
        ["Inactive"] = ("Off", "已关闭", "已關閉"),
        ["TimedMenu"] = ("Timed", "定时中", "定時中"),
        ["UntilMenu"] = ("Scheduled", "指定时间中", "指定時間中"),
        ["OpenSettings"] = ("Open settings", "打开设置", "開啟設定"),
        ["Exit"] = ("Exit Awake", "退出 Awake", "結束 Awake"),
        ["TrayMenu"] = ("Awake tray menu", "Awake 托盘菜单", "Awake 系統匣選單"),
        ["DisplayOn"] = ("Display on", "屏幕常亮", "螢幕亮起"),
        ["SaveError"] = ("Could not save settings", "无法保存设置", "無法儲存設定"),
        ["SaveErrorDetail"] = ("Changes were applied for this session but may not survive a restart.", "本次更改已应用，重启后可能恢复原设置。", "本次變更已套用，重新啟動後可能恢復原設定。"),
        ["StartupReadError"] = ("Could not read the startup setting", "无法读取开机启动设置", "無法讀取開機啟動設定"),
        ["StartupSaveError"] = ("Could not update the startup setting", "无法更新开机启动设置", "無法更新開機啟動設定"),
        ["StartupErrorDetail"] = ("Windows could not access the current user's startup registration.", "Windows 无法访问当前用户的开机启动项。", "Windows 無法存取目前使用者的開機啟動項。"),
        ["ApplyError"] = ("Could not apply settings", "无法应用设置", "無法套用設定"),
        ["DurationError"] = ("Enter a whole number from 1 to 10080 minutes.", "请输入 1 至 10080 之间的整数分钟数。", "請輸入 1 至 10080 之間的整數分鐘數。"),
        ["TimeError"] = ("The selected time is invalid in the local time zone.", "所选时间在本地时区中无效。", "所選時間在本地時區中無效。"),
        ["FutureError"] = ("Choose a future end time in the local time zone.", "请选择未来的结束时间。到期时间使用本地时区。", "請選擇未來的結束時間。到期時間使用本地時區。"),
        ["PowerError"] = ("Windows could not update the power request. Try again.", "Windows 未能更新电源请求，请重试。", "Windows 未能更新電源要求，請重試。"),
        ["DebugTitle"] = ("Awake (debug)", "Awake (调试)", "Awake (偵錯)")
    };

    internal static void SetLanguage(AppLanguage choice)
    {
        if (choice != AppLanguage.System) { language = choice; return; }
        var culture = CultureInfo.CurrentUICulture;
        if (culture.TwoLetterISOLanguageName != "zh") { language = AppLanguage.English; return; }
        string name = culture.Name;
        language = name.Contains("Hant", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith("-TW", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith("-HK", StringComparison.OrdinalIgnoreCase) ||
                   name.EndsWith("-MO", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.TraditionalChinese : AppLanguage.SimplifiedChinese;
    }

    internal static string Get(string key)
    {
        if (!Text.TryGetValue(key, out var value)) return key;
        return language switch
        {
            AppLanguage.SimplifiedChinese => value.Hans,
            AppLanguage.TraditionalChinese => value.Hant,
            _ => value.En
        };
    }

    internal static string Format(string key, params object[] args) => string.Format(Get(key), args);
}

// Keeps XAML text in sync when the language changes without recreating the window.
public sealed class Loc : DependencyObject
{
    private static readonly List<WeakReference<DependencyObject>> targets = new();
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
        "Key", typeof(string), typeof(Loc), new PropertyMetadata(null, KeyChanged));
    public static string GetKey(DependencyObject target) => (string)target.GetValue(KeyProperty);
    public static void SetKey(DependencyObject target, string value) => target.SetValue(KeyProperty, value);

    private static void KeyChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (args.NewValue is not string key) return;
        targets.Add(new(target));
        Apply(target, key);
    }

    private static void Apply(DependencyObject target, string key)
    {
        if (target is TextBlock text) text.Text = Strings.Get(key);
        else if (target is ContentControl content) content.Content = Strings.Get(key);
    }

    internal static void Refresh()
    {
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            if (targets[i].TryGetTarget(out var target)) Apply(target, GetKey(target));
            else targets.RemoveAt(i);
        }
    }
}
