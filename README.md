# Awake

Windows 桌面保活工具。通过 WinUI 3 设置窗口和系统托盘快捷菜单控制电脑的空闲睡眠与屏幕常亮请求。

[下载 1.0.4](https://github.com/allenlinyn/Awake/releases/tag/v1.0.4) · [English](#english)

![Awake 设置界面，简体中文、亚克力背景、深色主题](docs/awake-zh-cn-acrylic-dark.png)

## 下载

| 版本 | 下载 | 使用条件 |
| --- | --- | --- |
| 完整便携版 | [Awake-Portable-win-x64.zip](https://github.com/allenlinyn/Awake/releases/download/v1.0.4/Awake-Portable-win-x64.zip) | 约 72 MB，包含运行时，无需安装 .NET 或 Windows App Runtime |
| 轻量版 | [Awake-FrameworkDependent-win-x64.zip](https://github.com/allenlinyn/Awake/releases/download/v1.0.4/Awake-FrameworkDependent-win-x64.zip) | 约 9.5 MB，需要 .NET 9 Desktop Runtime x64 和 Windows App Runtime 2.7 x64 |

适用于 Windows 10 2004 及以上版本的 x64 系统。解压整个文件夹，运行 `Awake.Modern.exe`。完整便携版需将 `Awake.Modern.pri` 保留在程序旁。首次启动可能需要等待运行时解压。

轻量版运行时下载：[.NET 9](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) · [Windows App SDK](https://learn.microsoft.com/en-us/windows/apps/windows-app-sdk/downloads)

## 功能

- 无限保活、定时保活、指定时间结束
- 可选屏幕常亮，锁屏时暂停屏幕常亮请求，解锁后恢复
- WinUI 3 设置界面与托盘菜单，支持圆角、亚克力和键盘导航
- 左侧设置菜单集中管理外观与语言，可选择登录 Windows 时启动 Awake
- Mica、Mica Alt、亚克力、纯色背景及浅色、深色、跟随系统主题
- 简体中文、繁体中文、英文即时切换，支持高分屏
- 托盘图标随模式变化。关闭为灰色划线，无限为蓝色，定时为青色时钟，指定时间为紫色日历

启动时默认关闭保活。启用开机启动后，Awake 登录 Windows 时直接在托盘运行，不显示主窗口。关闭窗口会将程序留在托盘，双击托盘图标可打开设置，右键可切换模式或退出。外观和语言设置保存在程序目录的 `Data` 中，目录不可写时回退到用户的 LocalAppData。

同一 Windows 登录会话中只运行一个 Awake 实例。重复启动会打开已有实例的设置窗口。

Awake 使用 Windows 电源请求阻止空闲自动睡眠。主动睡眠、休眠和系统电源策略仍由 Windows 决定，程序不会主动唤醒已睡眠的电脑。

## 从源码构建

在 Windows 上安装 .NET 9 SDK，然后运行

```powershell
dotnet run --project .\Awake.WinUI\Awake.WinUI.csproj -c Release -p:Platform=x64
dotnet run --project .\Awake.Tests\Awake.Tests.csproj -c Release
.\Publish-Portable.ps1
.\Publish-Lightweight.ps1
```

发布脚本将压缩包写入 `artifacts/`。核心检查覆盖会话时长、截止时间和电源标志。锁屏、睡眠和恢复行为需在 Windows 设备上验证。

## 项目结构

- `Awake.WinUI` — WinUI 3 界面、托盘和设置
- `Awake.Core` — 会话时间与电源标志
- `Awake.WinUI/Services` — 电源请求、锁屏检测和托盘图标
- `Awake.Tests` — 核心检查

设计参考 [Microsoft PowerToys Awake](https://github.com/microsoft/PowerToys/tree/10bd9ffa7bd15a602fdb5b1ef90e24195178046b/src/modules/awake)。PowerToys 的 MIT 许可见 [licenses/PowerToys-MIT.txt](licenses/PowerToys-MIT.txt)。发布包附带所用运行时的相关许可和声明。

---

## English

Awake is a Windows keep-awake utility with a WinUI 3 settings window and a tray menu. It supports indefinite, timed and scheduled sessions, optional display-on requests, three interface languages, and configurable background materials.

Get either the [full portable edition](https://github.com/allenlinyn/Awake/releases/download/v1.0.4/Awake-Portable-win-x64.zip) or the [lightweight edition](https://github.com/allenlinyn/Awake/releases/download/v1.0.4/Awake-FrameworkDependent-win-x64.zip). The full edition includes its runtimes. The lightweight edition requires .NET 9 Desktop Runtime x64 and Windows App Runtime 2.7 x64.

Extract the entire folder and run `Awake.Modern.exe`. Closing the window leaves Awake in the system tray. Double-click the tray icon to reopen settings or right-click to change modes or exit. The Settings menu includes appearance, language, and an option to start Awake in the tray when you sign in to Windows. Awake prevents idle sleep through Windows power requests. Manual sleep and system power policies remain under Windows control.
