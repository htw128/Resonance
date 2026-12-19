using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using GUI.Models;
using OCES.Resonance.Core;

namespace GUI.Services;

public partial class SyncChannel : ObservableObject
{
    public string Id { get; }

    [ObservableProperty] AudioFileMeta? _selectedFile;

    [ObservableProperty] string? _filterCategory;

    /// <summary>
    /// 多标签筛选集合。点击 MetadataPanel / TagTree 的标签 toggle 增删。
    /// </summary>
    public ObservableCollection<string> FilterTags { get; } = new();

    /// <summary>
    /// 标签间组合模式：And=全部命中，Or=任一命中。
    /// </summary>
    [ObservableProperty] FilterTagMode _filterTagMode = FilterTagMode.And;

    [ObservableProperty] string _searchText = string.Empty;

    [ObservableProperty] string? _filterDirectory;

    [ObservableProperty] string _globalSearchText = string.Empty;

    public ObservableCollection<AudioFileMeta>? FileList { get; set; }

    [ObservableProperty] int _selectedIndex = -1;

    public event Action? RefreshRequested;

    /// <summary>
    /// 请求在窗口右上角弹出一条 Toast。任意持有本通道的 ViewModel 都可以发起，
    /// 由 <see cref="ViewModels.MainWindowViewModel"/> 统一转交给 Toast 宿主，
    /// 这样各子 ViewModel 不必反向持有主窗口 ViewModel。
    /// </summary>
    public event Action<ToastMessage>? ToastRequested;

    public SyncChannel(string id)
    {
        Id = id;
    }

    public void RequestRefresh()
    {
        RefreshRequested?.Invoke();
    }

    /// <summary>
    /// 请求弹出一条 Toast。可在后台线程调用，主窗口会把集合更新切回 UI 线程。
    /// </summary>
    public void RequestToast(ToastMessage message)
    {
        ToastRequested?.Invoke(message);
    }
}

/// <summary>
/// 多标签筛选的组合模式。
/// </summary>
public enum FilterTagMode
{
    And,
    Or,
}
