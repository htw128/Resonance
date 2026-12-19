using GUI.Models;

namespace GUI.Services;

/// <summary>
/// 应用菜单的唯一内容来源。
/// macOS 端由 MainWindow 渲染为 NativeMenu（系统菜单栏），
/// Windows / Linux 端由 MainWindow 渲染为汉堡按钮的 MenuFlyout，
/// 两端均从此处定义的模型构建，避免维护两份菜单。
/// </summary>
public static class MainMenuDefinition
{
    public static IReadOnlyList<AppMenuItem> Build()
    {
        List<AppMenuItem> items = [];

        // macOS 的 App 菜单（关于 / 偏好设置）已由 App.axaml / App.axaml.cs 定义，
        // 因此在 macOS 上不重复添加这个自定义的「Resonance」顶层菜单。
        if (!OperatingSystem.IsMacOS())
        {
            items.Add(new AppMenuItem
            {
                Header = "Resonance",
                Children =
                [
                    new AppMenuItem { HeaderKey = "Preferences", CommandKind = CommandKind.OpenSettings },
                ],
            });
        }

        items.Add(new AppMenuItem
        {
            HeaderKey = "Database",
            Children =
            [
                new AppMenuItem { HeaderKey = "ScanDirectory", CommandKind = CommandKind.ScanFolder },
                new AppMenuItem { IsSeparator = true },
                new AppMenuItem { HeaderKey = "MenuDeleteOrphanArtwork", CommandKind = CommandKind.CleanOrphanedArtwork },
                new AppMenuItem { HeaderKey = GetOpenDatabaseFolderMenuHeaderKey(), CommandKind = CommandKind.OpenDatabaseFolder },
            ],
        });

        items.Add(new AppMenuItem
        {
            Header = "Debug",
            Children =
            [
                new AppMenuItem 
                {
                    Header = "弹出成功toast",
                    CommandKind = CommandKind.SuccessToast,
                    CommandParameter = new ToastMessage { Title = "成功", Message = "这是一条信息提示", Level = ToastMessage.Levels.Success },
                },
                new AppMenuItem
                {
                    Header = "弹出警告toast",
                    CommandKind = CommandKind.WarningToast,
                    CommandParameter = new ToastMessage { Title = "警告", Message = "这是一条警告提示", Level = ToastMessage.Levels.Warning },
                },
                new AppMenuItem
                {
                    Header  = "弹出错误toast",
                    CommandKind = CommandKind.ErrorToast,
                    CommandParameter = new ToastMessage{ Title = "错误", Message = "这是一条错误提示",  Level = ToastMessage.Levels.Error },
                },
                new AppMenuItem { Header = "English", CommandKind = CommandKind.SwitchEnglish, CommandParameter = "en-US" },
                new AppMenuItem { Header = "中文", CommandKind = CommandKind.SwitchChinese, CommandParameter = "zh-CN" },
            ],
        });

        return items;
    }

    static string GetOpenDatabaseFolderMenuHeaderKey()
    {
        if (OperatingSystem.IsMacOS()) return "MacOsFileManager";
        if (OperatingSystem.IsWindows()) return "WindowsFileManager";
        return "OtherFileManager";
    }
}
