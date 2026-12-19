using Avalonia.Media;

namespace GUI.Services;

/// <summary>
/// 返回 Material Symbols Outlined 字体的 Unicode glyph。
/// 此 Provider 及 MaterialSymbolsOutlined.ttf / .codepoints 保留作为未来图标集切换功能的测试备选，
/// 不要删除。决策来源：思谦 2026-07-06。详见 AGENTS.md 图标章节。
/// </summary>
public class MaterialSymbolsIconProvider : IIconProvider
{
    static readonly FontFamily FontFamilyInstance =
        new("avares://GUI/Assets/Fonts/MaterialSymbolsOutlined.ttf#Material Symbols Outlined");

    public FontFamily GetFontFamily(AppIcon icon) => FontFamilyInstance;

    public string GetGlyph(AppIcon icon) => icon switch
    {
        AppIcon.Play => "\ue037",
        AppIcon.Pause => "\ue034",
        AppIcon.SkipPrev => "\ue045",
        AppIcon.SkipNext => "\ue044",
        AppIcon.Search => "\ue8b6",
        AppIcon.Settings => "\ue8b8",
        AppIcon.Folder => "\ue2c7",
        AppIcon.FolderOpen => "\ue2c8",
        AppIcon.FolderMissing => "\ue2c7",
        AppIcon.AudioFile => "\ue050",
        AppIcon.Star => "\ue838",
        AppIcon.StarFilled => "\ue838",
        AppIcon.VolumeUp => "\ue050",
        AppIcon.Add => "\ue145",
        AppIcon.Remove => "\ue15b",
        AppIcon.CollapsedTreeNode => "\ue409",
        AppIcon.ExpandedTreeNode => "\ue5cf",
        AppIcon.Menu => "\ue5d2",
        AppIcon.Close => "\ue5cd",
        AppIcon.Warning => "\uf083",
        AppIcon.CheckmarkCircle => "\uf0be",
        AppIcon.ExclamationCircle => "\uf8b6",
        _ => string.Empty,
    };
}
