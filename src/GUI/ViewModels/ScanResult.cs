namespace GUI.ViewModels;

/// <summary>一次目录扫描的结束方式。</summary>
public enum ScanOutcome
{
    /// <summary>正常跑完全部文件。</summary>
    Completed,

    /// <summary>用户主动取消。</summary>
    Cancelled,

    /// <summary>抛出异常中断。</summary>
    Failed,
}

/// <summary>
/// 扫描结束后传给 UI 层的结果快照。
/// <para>
/// 后台任务面板本身只关心过程（进度 / 状态），而「事后告知」——例如窗口右上角的
/// 扫描完成 Toast——需要计数与结束方式，因此由 <see cref="BackgroundTasksViewModel.ScanCompleted"/>
/// 携带这份数据交出，避免调用方再去翻任务条目。
/// </para>
/// </summary>
/// <param name="Outcome">结束方式。</param>
/// <param name="Total">发现的文件总数。</param>
/// <param name="Added">写入数据库的文件数。</param>
/// <param name="Skipped">被跳过的文件数（元数据缺失 / 校验失败 / 已存在 / 读取异常）。</param>
/// <param name="ErrorMessage">失败时的异常消息；其余情况为 null。</param>
public sealed record ScanResult(
    ScanOutcome Outcome,
    int Total,
    int Added,
    int Skipped,
    string? ErrorMessage = null);
