namespace GUI.Models;

/// <summary>
/// 菜单项对应的动作种类。菜单定义（MainMenuDefinition）只声明种类，
/// 具体命令由渲染层（NativeMenu / MenuFlyout）在运行时解析，
/// 从而保证 macOS 原生菜单与 Windows 窗口内菜单共用同一份内容定义。
/// </summary>
public enum CommandKind
{
    None,
    ScanFolder,
    CleanOrphanedArtwork,
    OpenDatabaseFolder,
    OpenSettings,
    SuccessToast,
    WarningToast,
    ErrorToast,
    SwitchEnglish,
    SwitchChinese,
}

/// <summary>
/// 平台无关的菜单项模型，是 macOS NativeMenu 与 Windows MenuFlyout 的单一内容来源。
/// </summary>
public sealed class AppMenuItem
{
    /// <summary>标题的本地化键；与 <see cref="Header"/> 二选一。</summary>
    public string? HeaderKey { get; init; }

    /// <summary>静态标题（不参与本地化）；与 <see cref="HeaderKey"/> 二选一。</summary>
    public string? Header { get; init; }

    /// <summary>是否为分隔线。</summary>
    public bool IsSeparator { get; init; }

    /// <summary>点击后执行的动作种类。</summary>
    public CommandKind CommandKind { get; init; }

    /// <summary>命令参数（如 ToastMessage、语言代码）。</summary>
    public object? CommandParameter { get; init; }

    /// <summary>子菜单项。</summary>
    public IReadOnlyList<AppMenuItem>? Children { get; init; }
}
