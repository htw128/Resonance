using Avalonia.Markup.Xaml;
using GUI.Services;

namespace GUI.Converters;

public class IconExtension : MarkupExtension
{
    public AppIcon Icon { get; set; }

    public IconExtension(AppIcon icon)
    {
        Icon = icon;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return IconService.Instance.GetGlyph(Icon);
    }
}

/// <summary>
/// 与 IconExtension 配套使用，确保 glyph 和字体始终来自同一个 IIconProvider，
/// 切换 IconService.Instance 时二者同步生效。
/// 用法：FontFamily="{icons:IconFont StarFilled}"（需传入 AppIcon 以获取对应字体）。
/// </summary>
public class IconFontExtension : MarkupExtension
{
    public AppIcon Icon { get; set; }

    public IconFontExtension(AppIcon icon)
    {
        Icon = icon;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return IconService.Instance.GetFontFamily(Icon);
    }
}
