using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GUI.Models;
using GUI.Services;
using GUI.Views;
using OCES.Resonance.Audio;
using OCES.Resonance.Core;

namespace GUI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    readonly SyncChannelManager _channelManager;
    readonly SyncChannel _channel;
    readonly IAudioEngine? _audioEngine;
    static SettingsView? s_settingsView;
    

    public TagTreeViewModel TagTreeVM { get; }
    public FileListViewModel FileListVM { get; }
    public MetadataPanelViewModel MetadataPanelVM { get; }
    public PlayerBarViewModel PlayerBarVM { get; }
    public BackgroundTasksViewModel BackgroundTasksVM { get; }

    /// <summary>
    /// 当前显示中的 Toast，索引 0 = 最上方（最新）。由 MainWindow 按此顺序自上而下排布并做位移动画，
    /// 每条 Toast 计时结束后自行从本集合移除。
    /// </summary>
    public ObservableCollection<ToastMessageViewModel> Toasts { get; } = [];

    static BackgroundTasksView? s_backgroundTasksView;

    [ObservableProperty] string _globalSearchText = string.Empty;

    /// <summary>搜索框是否有内容——用于控制「一键清除」按钮的显隐。</summary>
    [ObservableProperty] bool _hasGlobalSearchText;

    public MainWindowViewModel(IAudioEngine? audioEngine)
    {
        _audioEngine = audioEngine;
        _channelManager = new SyncChannelManager();
        _channel = _channelManager.Default;

        TagTreeVM = new TagTreeViewModel(_channel);
        FileListVM = new FileListViewModel(_channel);
        MetadataPanelVM = new MetadataPanelViewModel(_channel);
        PlayerBarVM = new PlayerBarViewModel(_channel);
        BackgroundTasksVM = new BackgroundTasksViewModel();

        BackgroundTasksVM.ScanCompleted += OnScanCompleted;

        // 任意子 ViewModel 通过 SyncChannel.RequestToast 发起的弹窗请求，统一在这里落到 Toast 宿主
        _channel.ToastRequested += ShowToast;

        LoadExistingData();
    }

    partial void OnGlobalSearchTextChanged(string value)
    {
        _channel.GlobalSearchText = value;
        _channel.SearchText = value;
        HasGlobalSearchText = !string.IsNullOrEmpty(value);
    }

    /// <summary>清空全局搜索框内容（会通过 SyncChannel 同步清空文件列表的搜索）。</summary>
    [RelayCommand]
    void ClearGlobalSearch()
    {
        GlobalSearchText = string.Empty;
    }

    void LoadExistingData()
    {
        try
        {
            Database.InitializeDatabase();
            TagTreeVM.LoadDataCommand.Execute(null);
            FileListVM.RefreshFilesCommand.Execute(null);
        }
        catch (Exception)
        {
            // 数据库尚未初始化或暂无数据
        }
    }

    void OnScanCompleted(ScanResult result)
    {
        // 回调来自后台线程：刷新列表与弹 Toast 都必须切回 UI 线程
        Dispatcher.UIThread.Post(() =>
        {
            TagTreeVM.LoadDataCommand.Execute(null);
            _channel.RequestRefresh();

            switch (result.Outcome)
            {
                case ScanOutcome.Cancelled:
                    // 用户主动取消，不打扰
                    return;

                case ScanOutcome.Failed:
                    _channel.RequestToast(new ToastMessage
                    {
                        Level = ToastMessage.Levels.Error,
                        Title = Loc["ScanFailedTitle"],
                        Message = Loc.GetFormatted("ScanFailedDetail", result.ErrorMessage ?? string.Empty),
                    });
                    return;

                default:
                    // 有文件被跳过时降级为 Warning，与设计稿「Scan finished with skipped files」一致
                    bool hasSkipped = result.Skipped > 0;
                    _channel.RequestToast(new ToastMessage
                    {
                        Level = hasSkipped ? ToastMessage.Levels.Warning : ToastMessage.Levels.Success,
                        Title = hasSkipped ? Loc["ScanSkippedTitle"] : Loc["ScanCompleteTitle"],
                        Message = hasSkipped
                            ? Loc.GetFormatted("ScanResultCounts", result.Added, result.Skipped)
                            : Loc.GetFormatted("ScanAddedOnly", result.Added),
                    });
                    return;
            }
        });
    }

    public void RequestScan(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory)) return;
        BackgroundTasksVM.StartScanCommand.Execute(directory);
    }

    [RelayCommand]
    void CleanOrphanedArtwork()
    {
        Database.DeleteOrphanedArtworks();
    }

    [RelayCommand]
    void OpenSettings()
    {
        if (s_settingsView is { IsVisible: true })
        {
            s_settingsView.Activate();
            return;
        }
        
        s_settingsView = new SettingsView();
        s_settingsView.Closed += (_, _) => s_settingsView = null;
        s_settingsView.Show();
    }

    [RelayCommand]
    void OpenBackgroundTasks()
    {
        if (s_backgroundTasksView is { IsVisible: true })
        {
            s_backgroundTasksView.Activate();
            return;
        }

        s_backgroundTasksView = new BackgroundTasksView { DataContext = BackgroundTasksVM };
        s_backgroundTasksView.Closed += (_, _) => s_backgroundTasksView = null;
        s_backgroundTasksView.Show();
    }

    [RelayCommand]
    void PopUpToast(ToastMessage? message)
    {
        if (message is null) return;

        ToastMessageViewModel toast = new(message);
        toast.Expired += OnToastExpired;

        // 插入到最前面：Toast 宿主按此顺序自上而下排列，新 Toast 出现在最上方，旧 Toast 向下让位
        Toasts.Insert(0, toast);
    }

    /// <summary>
    /// 弹出一条 Toast。这是业务代码的推荐入口：可以安全地在后台线程调用
    /// （集合更新与建视图必须在 UI 线程，这里会自动切回来）。
    /// </summary>
    public void ShowToast(ToastMessage message)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => ShowToast(message));
            return;
        }

        PopUpToast(message);
    }

    /// <summary>弹出一条 Toast 的便捷重载。</summary>
    public void ShowToast(string title, string message,
        ToastMessage.Levels level = ToastMessage.Levels.Success)
    {
        ShowToast(new ToastMessage { Title = title, Message = message, Level = level });
    }

    void OnToastExpired(object? sender, EventArgs e)
    {
        if (sender is not ToastMessageViewModel toast) return;

        toast.Expired -= OnToastExpired;
        Toasts.Remove(toast);
    }

    [RelayCommand]
    void SwitchCulture(string culture)
    {
        Console.WriteLine(@"Current Culture is " + Loc.CurrentCulture.Name);
        Loc.CurrentCulture = new CultureInfo(culture);
        Loc.SaveCulturePreference();
        Console.WriteLine(@"Culture string received " + culture);
    }

    [RelayCommand]
    void OpenDatabaseFolder()
    {
        
    }
}
