using CommunityToolkit.Mvvm.ComponentModel;

namespace GUI.ViewModels;

/// <summary>
/// 后台任务状态。
/// 成功 / 取消的任务会立即从列表移除，因此这里只需要区分「运行中」和「出错（保留在列表中）」。
/// </summary>
public enum BackgroundTaskState
{
    Running,
    Failed,
}

/// <summary>
/// 「后台任务」面板中的单个任务条目。
/// 每个条目自带一个 <see cref="CancellationTokenSource"/>：面板上的 × 按钮通过
/// <see cref="RequestCancel"/> 请求取消，真正的取消由任务自身的循环检测 Token 完成。
/// 刻意不继承 ViewModelBase，避免被 ViewLocator 当作可解析的页面 VM。
/// </summary>
public partial class BackgroundTaskItem : ObservableObject, IDisposable
{
    readonly CancellationTokenSource _cts = new();

    /// <summary>取消令牌；任务循环在每个处理步骤前检查。</summary>
    public CancellationToken CancellationToken => _cts.Token;

    /// <summary>任务主标题（对应设计稿 Work Brief）。</summary>
    [ObservableProperty] string _workBrief = string.Empty;

    /// <summary>任务详情，可多行（对应设计稿 Work Detail）。</summary>
    [ObservableProperty] string _workDetail = string.Empty;

    /// <summary>任务进度，取值 0..1。</summary>
    [ObservableProperty] double _progress;

    /// <summary>是否为列表最后一项；用于隐藏末项底部的分隔线。</summary>
    [ObservableProperty] bool _isLast;

    /// <summary>任务状态。</summary>
    [ObservableProperty] BackgroundTaskState _state = BackgroundTaskState.Running;

    /// <summary>是否正在运行。</summary>
    public bool IsRunning => State == BackgroundTaskState.Running;

    /// <summary>是否已释放（条目已从列表移除）；后台线程据此停止回报进度。</summary>
    public bool IsDisposed { get; private set; }

    /// <summary>请求取消任务；任务循环在下一次检查 Token 时退出。</summary>
    public void RequestCancel()
    {
        if (!IsRunning || IsDisposed) return;

        _cts.Cancel();
    }

    public void Dispose()
    {
        if (IsDisposed) return;

        IsDisposed = true;
        _cts.Dispose();
    }

    partial void OnStateChanged(BackgroundTaskState value)
    {
        OnPropertyChanged(nameof(IsRunning));
    }
}
