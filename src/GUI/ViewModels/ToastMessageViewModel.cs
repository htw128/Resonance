using System.Diagnostics;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using GUI.Models;
using GUI.Services;

namespace GUI.ViewModels;

/// <summary>
/// 单条 Toast 的 ViewModel：把领域模型 <see cref="ToastMessage"/> 翻译成视图需要的一切
/// （文案、图标、按级别取的设计稿配色），并负责自己的倒计时生命周期。
/// <para>
/// 倒计时规则：默认存活 <see cref="DefaultDurationSeconds"/> 秒；鼠标悬停在 Toast 上时暂停，
/// 移开继续。计时结束触发 <see cref="Expired"/>，由 <see cref="MainWindowViewModel"/> 从列表中移除。
/// </para>
/// </summary>
public partial class ToastMessageViewModel : ViewModelBase, IDisposable
{
    /// <summary>Toast 存活时长（秒）。</summary>
    public const double DefaultDurationSeconds = 5.0;

    /// <summary>倒计时刷新间隔：约 60fps，保证进度条平滑推进。</summary>
    static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(16);

    readonly DispatcherTimer _timer;
    readonly Stopwatch _watch = new();
    readonly ToastPalette _palette;

    bool _isFinished;

    /// <param name="message">要展示的领域模型。</param>
    public ToastMessageViewModel(ToastMessage message)
    {
        Model = message;
        _palette = ToastPalette.For(message.Level);

        // 图标与设计稿一致：Success = 圆圈对勾，Warning = 圆圈感叹号，Error = 三角感叹号
        AppIcon icon = message.Level switch
        {
            ToastMessage.Levels.Success => AppIcon.CheckmarkCircle,
            ToastMessage.Levels.Warning => AppIcon.ExclamationCircle,
            _ => AppIcon.Warning,
        };

        IconGlyph = IconService.Instance.GetGlyph(icon);
        IconFont = IconService.Instance.GetFontFamily(icon);

        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TickInterval };
        _timer.Tick += OnTick;
    }

    /// <summary>计时结束（进度走满）时触发。</summary>
    public event EventHandler? Expired;

    /// <summary>原始领域模型。</summary>
    public ToastMessage Model { get; }

    public string Title => Model.Title;

    public string Message => Model.Message;

    public ToastMessage.Levels Level => Model.Level;

    /// <summary>图标字形（来自 <see cref="IconService"/> 的当前图标集）。</summary>
    public string IconGlyph { get; }

    /// <summary>图标字形所属字体，必须与 <see cref="IconGlyph"/> 成对使用。</summary>
    public FontFamily IconFont { get; }

    /// <summary>倒计时进度 0..1，0 表示刚开始计时。</summary>
    [ObservableProperty] double _progress;

    // === 以下画刷全部来自设计稿配色，由 View 直接绑定 ===

    public IBrush SurfaceBrush => _palette.Surface;

    public IBrush BorderBrush => _palette.Border;

    public IBrush AccentBrush => _palette.Accent;

    public IBrush ProgressTrackBrush => _palette.ProgressTrack;

    public IBrush IconBackgroundBrush => _palette.IconBackground;

    public IBrush IconBorderBrush => _palette.IconBorder;

    public IBrush IconGlyphBrush => _palette.IconGlyph;

    public IBrush TitleBrush => _palette.Title;

    public IBrush MessageBrush => _palette.Message;

    /// <summary>开始（或继续）倒计时；重复调用无副作用。</summary>
    public void Start()
    {
        if (_isFinished || _timer.IsEnabled) return;

        _watch.Start();
        _timer.Start();
    }

    /// <summary>暂停倒计时（鼠标悬停），进度条同步停在同一位置。</summary>
    public void Pause()
    {
        if (_isFinished) return;

        _watch.Stop();
        _timer.Stop();
    }

    /// <summary>恢复倒计时（鼠标移开）。</summary>
    public void Resume()
    {
        if (_isFinished) return;

        _watch.Start();
        _timer.Start();
    }

    /// <summary>由视图的指针悬停状态驱动暂停/恢复。</summary>
    public void SetPointerOver(bool isPointerOver)
    {
        if (isPointerOver) Pause();
        else Resume();
    }

    public void Dispose()
    {
        _timer.Tick -= OnTick;
        _timer.Stop();
        _watch.Stop();
        _isFinished = true;
    }

    void OnTick(object? sender, EventArgs e)
    {
        double progress = _watch.Elapsed.TotalSeconds / DefaultDurationSeconds;

        if (progress >= 1)
        {
            Progress = 1;
            Finish();
            return;
        }

        Progress = progress;
    }

    void Finish()
    {
        if (_isFinished) return;

        _isFinished = true;
        _timer.Stop();
        _watch.Stop();
        Expired?.Invoke(this, EventArgs.Empty);
    }
}
