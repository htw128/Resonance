using Avalonia.Media;
using Avalonia.Media.Immutable;
using GUI.Models;

namespace GUI.ViewModels;

/// <summary>
/// 一档 Toast 的配色方案。
/// 数值直接取自设计稿（<c>designs/Resonance.sketch</c>）的 Toast - Success / Warning / Error 三个画框：
/// 这三档用的是自定义配色，并未纳入 Material 3 主题 token，因此不随明暗主题切换。
/// </summary>
internal sealed class ToastPalette
{
    /// <summary>Toast 背景填充色。</summary>
    public required IBrush Surface { get; init; }

    /// <summary>Toast 外描边色（1px）。</summary>
    public required IBrush Border { get; init; }

    /// <summary>左侧 HeadLine 强调竖条 + 倒计时进度已填充部分的颜色。</summary>
    public required IBrush Accent { get; init; }

    /// <summary>倒计时进度轨道色。</summary>
    public required IBrush ProgressTrack { get; init; }

    /// <summary>图标块底色。</summary>
    public required IBrush IconBackground { get; init; }

    /// <summary>图标块描边色。</summary>
    public required IBrush IconBorder { get; init; }

    /// <summary>图标字形颜色。</summary>
    public required IBrush IconGlyph { get; init; }

    /// <summary>Title 文字色。</summary>
    public required IBrush Title { get; init; }

    /// <summary>Message 文字色。</summary>
    public required IBrush Message { get; init; }

    static readonly ToastPalette SuccessPalette = new()
    {
        Surface = Brush("#0E1812"),
        Border = Brush("#186434"),
        Accent = Brush("#21C45E"),
        ProgressTrack = Brush("#052D16"),
        IconBackground = Brush("#052D16"),
        IconBorder = Brush("#186434"),
        IconGlyph = Brush("#46D47A"),
        Title = Brush("#BAF6CF"),
        Message = Brush("#6EC38D"),
    };

    static readonly ToastPalette WarningPalette = new()
    {
        Surface = Brush("#19150F"),
        Border = Brush("#844C0E"),
        Accent = Brush("#E9B30A"),
        ProgressTrack = Brush("#421F05"),
        IconBackground = Brush("#421F05"),
        IconBorder = Brush("#A06107"),
        IconGlyph = Brush("#F7D845"),
        Title = Brush("#FDEE89"),
        Message = Brush("#9A8C54"),
    };

    static readonly ToastPalette ErrorPalette = new()
    {
        Surface = Brush("#181113"),
        Border = Brush("#7F1D1C"),
        Accent = Brush("#EF4443"),
        ProgressTrack = Brush("#440A0A"),
        IconBackground = Brush("#440A0A"),
        IconBorder = Brush("#991A1B"),
        IconGlyph = Brush("#EF6B6C"),
        Title = Brush("#F8C4C5"),
        Message = Brush("#BB7B7B"),
    };

    /// <summary>按告警级别取对应配色；未知级别按错误档处理（错误最醒目，宁可过强不可漏报）。</summary>
    public static ToastPalette For(ToastMessage.Levels level) => level switch
    {
        ToastMessage.Levels.Success => SuccessPalette,
        ToastMessage.Levels.Warning => WarningPalette,
        _ => ErrorPalette,
    };

    static IBrush Brush(string hex) => new ImmutableSolidColorBrush(Color.Parse(hex));
}
