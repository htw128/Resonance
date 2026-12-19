using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using OCES.Resonance.Core;

namespace GUI.ViewModels;

/// <summary>
/// 「后台任务」面板的 ViewModel，同时是应用的轻量后台任务调度中心。
/// 目前唯一的真实任务类型是「扫描目录」：扫描在后台线程执行，进度通过
/// <see cref="BackgroundTaskItem"/> 回传到面板；成功 / 取消的条目自动移除，
/// 出错的条目保留（header 入口显示警告图标），由用户手动清除。
/// header 总进度入口（<see cref="HasTasks"/> / <see cref="HasError"/> / <see cref="OverallProgress"/>）
/// 与 <see cref="Views.BackgroundTasksView"/> 共用同一实例。
/// </summary>
public partial class BackgroundTasksViewModel : ViewModelBase
{
    /// <summary>进度回报的最小间隔（毫秒），避免上万次 Dispatcher 派发把 UI 线程淹掉。</summary>
    const int ProgressReportIntervalMs = 80;

    /// <summary>
    /// 扫描任务的串行闸门：SQLite 单文件数据库并发写入会互相锁库，
    /// 因此同一时间只允许一个扫描任务写入，其余任务排队等待（面板上显示「等待其他任务完成…」）。
    /// </summary>
    static readonly SemaphoreSlim ScanGate = new(1, 1);

    /// <summary>后台任务列表。</summary>
    public ObservableCollection<BackgroundTaskItem> Tasks { get; } = [];

    /// <summary>是否存在后台任务（运行中或出错未清除）；无任务时 header 进度入口隐藏。</summary>
    public bool HasTasks => Tasks.Count > 0;

    /// <summary>是否存在运行中的任务；决定 header 入口是否显示进度条。</summary>
    public bool HasRunningTask => Tasks.Any(t => t.IsRunning);

    /// <summary>是否存在出错的任务；header 入口显示警告图标。</summary>
    public bool HasError => Tasks.Any(t => t.State == BackgroundTaskState.Failed);

    /// <summary>整体进度（0..1）：各任务进度的算术平均。</summary>
    public double OverallProgress => Tasks.Count == 0 ? 0 : Tasks.Average(t => t.Progress);

    /// <summary>
    /// 任一任务结束（成功 / 取消 / 出错）后触发，用于刷新目录树与文件列表；
    /// 同时携带本次扫描的结果快照，供调用方展示计数或错误原因。
    /// </summary>
    public event Action<ScanResult>? ScanCompleted;

    public BackgroundTasksViewModel()
    {
        Tasks.CollectionChanged += OnTasksChanged;
        
    }

    /// <summary>启动一次目录扫描后台任务。</summary>
    [RelayCommand]
    void StartScan(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;

        BackgroundTaskItem item = new()
        {
            WorkBrief = Loc.GetFormatted("ScanFolderBrief", GetFolderName(directory)),
            WorkDetail = Loc["ScanPreparing"],
        };

        Tasks.Add(item);
        _ = Task.Run(() => RunScan(item, directory));
    }

    /// <summary>
    /// 面板上的 × 按钮：运行中 → 请求取消；已出错 → 清除该错误条目。
    /// </summary>
    [RelayCommand]
    void CancelTask(BackgroundTaskItem? item)
    {
        if (item is null) return;

        if (item.IsRunning)
        {
            item.RequestCancel();
            return;
        }

        RemoveTask(item);
    }

    /// <summary>扫描任务的执行体（后台线程）。</summary>
    void RunScan(BackgroundTaskItem item, string directory)
    {
        CancellationToken token = item.CancellationToken;
        int total = 0;
        int processed = 0;
        int added = 0;
        int skipped = 0;
        bool failed = false;
        bool gateAcquired = false;
        ScanOutcome outcome = ScanOutcome.Completed;
        string? errorMessage = null;

        try
        {
            // 已有扫描在跑时，先显示排队状态，等闸门释放后再开始
            if (!ScanGate.Wait(0))
            {
                PostDetail(item, Loc["ScanQueued"]);
                ScanGate.Wait(token);
            }

            gateAcquired = true;
            PostDetail(item, Loc["ScanDiscovering"]);

            Database.InitializeDatabase();
            token.ThrowIfCancellationRequested();

            List<string> files = new AudioFileScanner().ScanDirectory(directory, recursive: true).ToList();
            total = files.Count;
            Post(item, () =>
            {
                item.Progress = 0;
                item.WorkDetail = BuildDetail(total, processed, added, skipped, string.Empty);
            });

            AudioMetadataReader reader = new();
            AudioFileMetaValidator validator = new();
            Stopwatch reportTimer = Stopwatch.StartNew();
            long lastReportMs = 0;

            foreach (string filePath in files)
            {
                token.ThrowIfCancellationRequested();

                processed++;
                string fileName = Path.GetFileName(filePath);

                try
                {
                    FileInfo fileInfo = new(filePath);
                    AudioFileMeta? meta = reader.ReadMetadata(fileInfo);

                    if (meta == null
                        || !validator.Validate(meta, out _)
                        || Database.EntryExists(meta.Fingerprint, meta.Path))
                    {
                        skipped++;
                    }
                    else
                    {
                        Database.AddEntry(meta);
                        added++;
                    }
                }
                catch (Exception)
                {
                    skipped++;
                }

                // 节流：每 ProgressReportIntervalMs 派发一次 UI 更新（首尾一定更新）
                long nowMs = reportTimer.ElapsedMilliseconds;
                bool isLastFile = processed == total;
                if (isLastFile || nowMs - lastReportMs >= ProgressReportIntervalMs)
                {
                    lastReportMs = nowMs;
                    ReportProgress(item, processed, total, added, skipped, fileName);
                }
            }

            Post(item, () =>
            {
                item.Progress = 1;
                item.WorkDetail = Loc.GetFormatted("ScanComplete", added, skipped);
            });
        }
        catch (OperationCanceledException)
        {
            // 用户取消：条目直接移除，无需展示取消状态
            outcome = ScanOutcome.Cancelled;
        }
        catch (Exception ex)
        {
            failed = true;
            outcome = ScanOutcome.Failed;
            errorMessage = ex.Message;
            Post(item, () =>
            {
                item.State = BackgroundTaskState.Failed;
                item.WorkDetail = Loc.GetFormatted("ScanError", ex.Message);
            });
        }
        finally
        {
            if (gateAcquired)
                ScanGate.Release();

            if (!failed)
            {
                Post(item, () => RemoveTask(item));
            }

            ScanCompleted?.Invoke(new ScanResult(outcome, total, added, skipped, errorMessage));
        }
    }

    /// <summary>构建多行任务详情（与设计稿的三行状态 + 当前文件名一致）。</summary>
    string BuildDetail(int total, int processed, int added, int skipped, string currentFile)
    {
        string detail = Loc.GetFormatted("ScanParsing", total)
                        + $"\n{Loc["Processed"]}{processed} / {total}"
                        + $"\n{Loc.GetFormatted("AddedFormat", added)}   {Loc.GetFormatted("SkippedFormat", skipped)}";

        if (!string.IsNullOrEmpty(currentFile))
            detail += $"\n{currentFile}";

        return detail;
    }

    void ReportProgress(BackgroundTaskItem item, int processed, int total, int added, int skipped, string currentFile)
    {
        double progress = total > 0 ? (double)processed / total : 0;
        string detail = BuildDetail(total, processed, added, skipped, currentFile);

        Post(item, () =>
        {
            item.Progress = progress;
            item.WorkDetail = detail;
        });
    }

    static void PostDetail(BackgroundTaskItem item, string detail)
        => Post(item, () => item.WorkDetail = detail);

    /// <summary>把属性更新切回 UI 线程（后台线程不能直接改绑定属性 / 集合）。</summary>
    static void Post(BackgroundTaskItem item, Action action)
        => Dispatcher.UIThread.Post(() =>
        {
            // 条目已移除（任务结束后）就不再更新，避免无用通知
            if (item.IsDisposed) return;
            action();
        });

    /// <summary>移除并释放任务条目（必须在 UI 线程调用）。</summary>
    void RemoveTask(BackgroundTaskItem item)
    {
        if (!Tasks.Remove(item)) return;

        item.Dispose();
    }

    /// <summary>取目录名作为任务标题参数；根目录等取不到名字时回退为完整路径。</summary>
    static string GetFolderName(string directory)
    {
        string trimmed = directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? directory : name;
    }

    void OnTasksChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (BackgroundTaskItem item in e.NewItems)
                item.PropertyChanged += OnItemPropertyChanged;
        }

        if (e.OldItems is not null)
        {
            foreach (BackgroundTaskItem item in e.OldItems)
                item.PropertyChanged -= OnItemPropertyChanged;
        }

        UpdateLastFlags();
        NotifyHeaderState();
    }

    void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(BackgroundTaskItem.Progress))
        {
            OnPropertyChanged(nameof(OverallProgress));
        }
        else if (e.PropertyName is nameof(BackgroundTaskItem.State))
        {
            NotifyHeaderState();
        }
    }

    void NotifyHeaderState()
    {
        OnPropertyChanged(nameof(HasTasks));
        OnPropertyChanged(nameof(HasRunningTask));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(OverallProgress));
    }

    void UpdateLastFlags()
    {
        for (int i = 0; i < Tasks.Count; i++)
        {
            Tasks[i].IsLast = i == Tasks.Count - 1;
        }
    }
}
