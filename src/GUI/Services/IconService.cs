namespace GUI.Services;

/// <summary>
/// 静态工厂，默认返回 FluentUiIconProvider。
/// MaterialSymbolsIconProvider 保留为可切换备选（未来图标集切换功能）。
/// </summary>
public static class IconService
{
    public static IIconProvider Instance { get; } = new FluentUiIconProvider();
}
