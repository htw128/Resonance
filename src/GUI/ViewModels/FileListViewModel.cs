using System.Collections.ObjectModel;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GUI.Services;
using OCES.Resonance.Core;

namespace GUI.ViewModels;

public partial class FileListViewModel : ViewModelBase
{
    readonly SyncChannel _channel;

    public ObservableCollection<AudioFileMeta> Files { get; } = new();

    [ObservableProperty] AudioFileMeta? _selectedFile;

    [ObservableProperty] string _searchText = string.Empty;

    [ObservableProperty] string? _selectedSortBy = "date_added";
    [ObservableProperty] bool _sortDescending = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    double? _filterMinDuration;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    double? _filterMaxDuration;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    int? _filterSampleRate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    int? _filterChannels;

    [ObservableProperty] bool _isLoading;

    [ObservableProperty] int _fileCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    string? _filterDirectory;

    [ObservableProperty] int _totalFileCount;

    /// <summary>
    /// Filter Bar 上展示的激活筛选条件（分类/标签）。
    /// 镜像 SyncChannel 的 FilterCategory + FilterTags 集合。
    /// </summary>
    public ObservableCollection<FilterChip> ActiveFilterChips { get; } = new();

    public bool HasActiveFilterChips => ActiveFilterChips.Count > 0;

    /// <summary>
    /// 是否存在任何筛选条件（分类/标签/目录/采样率/时长/声道），
    /// 控制 Filter Bar 上「清除筛选」按钮的显隐。
    /// </summary>
    public bool HasActiveFilters =>
        HasActiveFilterChips
        || !string.IsNullOrWhiteSpace(FilterDirectory)
        || FilterMinDuration != null
        || FilterMaxDuration != null
        || FilterSampleRate != null
        || FilterChannels != null;

    /// <summary>
    /// 是否有标签筛选（仅 Tag 类型 chip），控制 AND/OR 分段按钮 + 清除按钮显隐。
    /// </summary>
    public bool HasTagFilters => ActiveFilterChips.Any(c => c.Kind == FilterChipKind.Tag);

    /// <summary>
    /// 当前是否为 OR 模式（供分段按钮绑定）。
    /// </summary>
    public bool IsOrFilterMode
    {
        get => _channel.FilterTagMode == FilterTagMode.Or;
        set
        {
            FilterTagMode newMode = value ? FilterTagMode.Or : FilterTagMode.And;
            if (_channel.FilterTagMode == newMode) return;
            _channel.FilterTagMode = newMode;
            OnPropertyChanged();
            RefreshFiles();
        }
    }

    /// <summary>
    /// 切换标签组合模式（供分段按钮 Command 绑定）。
    /// </summary>
    [RelayCommand]
    void SetFilterTagMode(string mode)
    {
        _channel.FilterTagMode = mode.Equals("Or", StringComparison.OrdinalIgnoreCase)
            ? FilterTagMode.Or
            : FilterTagMode.And;
        OnPropertyChanged(nameof(IsOrFilterMode));
        RefreshFiles();
    }

    /// <summary>
    /// DataGrid 列宽配置。Key 为 ColumnId（对应 AudioFileMeta 属性名）。
    /// View 层通过 Behavior 读取并应用到 DataGrid 列。
    /// </summary>
    public Dictionary<string, Preferences.ColumnWidthConfig> ColumnWidths { get; private set; } = new();
    
    public bool IsEmptyResultVisible
    {
        get { return !IsLoading && Files.Count == 0; }
    }

    public string EmptyResultString
    {
        get
        {
            return TotalFileCount == 0 ? Loc["NoFilesHint"] : Loc["NothingFoundHint"];
        }
    }

    public string ResultString
    {
        get
        {
            return FileCount < 2
                ? string.Format(Loc["ResultStringSingle"], FileCount)
                : string.Format(Loc["ResultStringPlural"], FileCount);
        }
    }

    public string[] SortOptions { get; } =
    [
        "date_added", "filename", "duration", "sample_rate", "channels", "rating", "type", "category",
    ];

    public int[] SampleRateOptions { get; } = [44100, 48000, 96000, 192000];

    /// <summary>
    /// Filter Bar 的 SR 筛选下拉项（All + 常用采样率）。
    /// </summary>
    static readonly SampleRateFilterOption[] DefaultSampleRateFilterOptions =
    [
        new(LocalizationService.Instance["FilterAll"], null),
        new("44.1k", 44100),
        new("48k", 48000),
        new("96k", 96000),
        new("192k", 192000),
    ];

    public SampleRateFilterOption[] SampleRateFilterOptions => DefaultSampleRateFilterOptions;

    /// <summary>
    /// 排序菜单选项（DB 字段 key + 本地化显示名）。
    /// </summary>
    static readonly SortOption[] DefaultSortDisplayOptions =
    [
        new("date_added", LocalizationService.Instance["DateAdded"]),
        new("filename", LocalizationService.Instance["Name"]),
        new("duration", LocalizationService.Instance["DurationTitle"]),
        new("sample_rate", LocalizationService.Instance["SampleRateTitle"]),
        new("channels", LocalizationService.Instance["Channels"]),
        new("rating", LocalizationService.Instance["Rating"]),
        new("type", LocalizationService.Instance["Type"]),
        new("category", LocalizationService.Instance["Category"]),
    ];

    public SortOption[] SortDisplayOptions => DefaultSortDisplayOptions;

    /// <summary>
    /// Filter Bar 当前选中的 SR 下拉项（默认 All）。
    /// </summary>
    [ObservableProperty] SampleRateFilterOption? _selectedSampleRateFilter = DefaultSampleRateFilterOptions[0];

    /// <summary>
    /// 排序按钮上的当前排序显示名（如 "Sort by: Name"）。
    /// </summary>
    public string SortDisplay
    {
        get
        {
            foreach (SortOption opt in SortDisplayOptions)
                if (opt.Key == SelectedSortBy) return $"{Loc["SortByField"]} {opt.Display}";
            return $"{Loc["SortByField"]} {Loc["Name"]}";
        }
    }

    partial void OnSelectedSampleRateFilterChanged(SampleRateFilterOption? value)
    {
        FilterSampleRate = value?.Rate;
        RefreshFiles();
    }

    partial void OnSelectedSortByChanged(string? value)
    {
        OnPropertyChanged(nameof(SortDisplay));
    }

    /// <summary>
    /// 排序菜单命令（按 key 切换排序字段）。
    /// </summary>
    [RelayCommand]
    void SetSort(string key)
    {
        SelectedSortBy = key;
        RefreshFiles();
    }

    public FileListViewModel(SyncChannel channel)
    {
        _channel = channel;
        LoadColumnWidths();

        _channel.FileList = Files;
        _channel.RefreshRequested += () => DoRefresh(restoreScrollPosition: true);

        // FilterTags 是集合，增删触发 CollectionChanged 而非 PropertyChanged
        _channel.FilterTags.CollectionChanged += (_, _) =>
        {
            SyncActiveFilterChips();
            RefreshFiles();
        };

        _channel.PropertyChanged += (_, e) =>
        {
            switch (e.PropertyName)
            {
                case nameof(SyncChannel.FilterCategory):
                case nameof(SyncChannel.FilterTagMode):
                case nameof(SyncChannel.SearchText):
                case nameof(SyncChannel.FilterDirectory):
                    SearchText = _channel.SearchText;
                    FilterDirectory = _channel.FilterDirectory;
                    OnPropertyChanged(nameof(IsOrFilterMode));
                    SyncActiveFilterChips();
                    RefreshFiles();
                    break;
            }
        };
    }

    partial void OnSelectedFileChanged(AudioFileMeta? value)
    {
        _channel.SelectedFile = value;
        if (value != null)
        {
            _channel.SelectedIndex = Files.IndexOf(value);
        }
    }

    partial void OnFileCountChanged(int value)
    {
        OnPropertyChanged(nameof(ResultString));
        OnPropertyChanged(nameof(IsEmptyResultVisible));
        OnPropertyChanged(nameof(EmptyResultString));
    }

    partial void OnIsLoadingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsEmptyResultVisible));
        OnPropertyChanged(nameof(EmptyResultString));
    }

    partial void OnTotalFileCountChanged(int value)
    {
        OnPropertyChanged(nameof(IsEmptyResultVisible));
        OnPropertyChanged(nameof(EmptyResultString));
    }

    [RelayCommand]
    void RefreshFiles() => DoRefresh(restoreScrollPosition: false);

    /// <summary>
    /// 内容数据刷新（元数据落库等 RequestRefresh 路径）完成后，请求视图将视口滚动到选中行，保留浏览位置。
    /// 搜索/筛选/排序等新查询走 RefreshFiles()（restoreScrollPosition=false），Clear 后自然回到顶部。
    /// </summary>
    public event Action? ScrollToSelectionRequested;

    void DoRefresh(bool restoreScrollPosition)
    {
        try
        {
            int? selectedId = _channel.SelectedFile?.Id;

            TotalFileCount = Database.GetTotalCount();
            
            IsLoading = true;
            Files.Clear();

            string? search = string.IsNullOrWhiteSpace(_channel.SearchText) ? null : _channel.SearchText;
            string? dirFilter = _channel.FilterDirectory;

            IEnumerable<AudioFileMeta> entries = Database.QueryEntries(
                searchText: search,
                category: _channel.FilterCategory,
                sortBy: SelectedSortBy,
                sortDescending: SortDescending,
                minDuration: FilterMinDuration,
                maxDuration: FilterMaxDuration,
                sampleRate: FilterSampleRate,
                channels: FilterChannels,
                limit: int.MaxValue
            );

            foreach (AudioFileMeta entry in entries)
            {
                if (!string.IsNullOrWhiteSpace(dirFilter) &&
                    !IsUnderDirectory(entry.Directory, dirFilter))
                    continue;

                // 多标签 AND/OR 过滤
                if (_channel.FilterTags.Count > 0)
                {
                    string[] entryTags = entry.Tags?.Split(',', StringSplitOptions.TrimEntries)
                                          ?? Array.Empty<string>();
                    bool matches = _channel.FilterTagMode == FilterTagMode.And
                        ? _channel.FilterTags.All(ft =>
                            entryTags.Any(et => et.Equals(ft, StringComparison.OrdinalIgnoreCase)))
                        : _channel.FilterTags.Any(ft =>
                            entryTags.Any(et => et.Equals(ft, StringComparison.OrdinalIgnoreCase)));
                    if (!matches) continue;
                }
                Files.Add(entry);
            }

            FileCount = Files.Count;
            IsLoading = false;

            // 恢复刷新前的选中项（Dapper 每次返回新实例，需按 Id 重新匹配；被筛选掉则清空）
            if (selectedId is { } id)
            {
                SelectedFile = Files.FirstOrDefault(f => f.Id == id);
            }
        }
        catch (Exception)
        {
            IsLoading = false;
        }

        if (restoreScrollPosition && SelectedFile != null)
        {
            ScrollToSelectionRequested?.Invoke();
        }
    }

    /// <summary>
    /// 判断文件所在目录是否属于筛选目录（含其子目录）。
    /// 按路径分隔符边界比对，避免 “/A/Boom” 误命中 “/A/Boom Library”。
    /// </summary>
    static bool IsUnderDirectory(string? fileDirectory, string directory)
    {
        if (string.IsNullOrEmpty(fileDirectory)) return false;

        string dir = directory.TrimEnd('/', '\\');
        if (dir.Length == 0) return true; // 根目录（如 “/”）匹配全部

        if (!fileDirectory.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) return false;
        if (fileDirectory.Length == dir.Length) return true;

        char next = fileDirectory[dir.Length];
        return next is '/' or '\\';
    }

    [RelayCommand]
    void ApplyFilters()
    {
        RefreshFiles();
    }

    [RelayCommand]
    void ResetFilters()
    {
        FilterMinDuration = null;
        FilterMaxDuration = null;
        FilterSampleRate = null;
        FilterChannels = null;
        SelectedSampleRateFilter = DefaultSampleRateFilterOptions[0];
        _channel.SearchText = string.Empty;
        _channel.FilterCategory = null;
        _channel.FilterTags.Clear();
        _channel.FilterTagMode = FilterTagMode.And;
        // 目录筛选来自 TagTree 的选中节点，清空通道值后 TagTree 会跟随取消选中
        _channel.FilterDirectory = null;
        FilterDirectory = null;
        SearchText = string.Empty;
        OnPropertyChanged(nameof(IsOrFilterMode));
        RefreshFiles();
    }

    /// <summary>
    /// 把 SyncChannel 的 FilterCategory / FilterTags 同步到 ActiveFilterChips。
    /// </summary>
    void SyncActiveFilterChips()
    {
        ActiveFilterChips.Clear();
        if (!string.IsNullOrWhiteSpace(_channel.FilterCategory))
            ActiveFilterChips.Add(new FilterChip(FilterChipKind.Category, _channel.FilterCategory!));
        foreach (string tag in _channel.FilterTags)
            ActiveFilterChips.Add(new FilterChip(FilterChipKind.Tag, tag));
        OnPropertyChanged(nameof(HasActiveFilterChips));
        OnPropertyChanged(nameof(HasTagFilters));
        OnPropertyChanged(nameof(HasActiveFilters));
    }

    /// <summary>
    /// 移除单个筛选 chip。
    /// Category: 置空 FilterCategory；Tag: 从 FilterTags 集合移除。
    /// SyncChannel 变化会触发 CollectionChanged/PropertyChanged → SyncActiveFilterChips + RefreshFiles。
    /// </summary>
    [RelayCommand]
    void RemoveFilterChip(FilterChip? chip)
    {
        if (chip is null) return;
        switch (chip.Kind)
        {
            case FilterChipKind.Category:
                _channel.FilterCategory = null;
                break;
            case FilterChipKind.Tag:
                int idx = -1;
                for (int i = 0; i < _channel.FilterTags.Count; i++)
                {
                    if (_channel.FilterTags[i].Equals(chip.Name, StringComparison.OrdinalIgnoreCase))
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx >= 0)
                    _channel.FilterTags.RemoveAt(idx);
                break;
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        _channel.SearchText = value;
    }

    /// <summary>
    /// 从偏好设置加载列宽，缺失的列使用默认值
    /// </summary>
    public void LoadColumnWidths()
    {
        ColumnWidths = Prefs.LoadColumnWidths();
    }

    /// <summary>
    /// Behavior 监听列宽变化时调用，更新内存中的列宽配置
    /// </summary>
    public void UpdateColumnWidth(string columnId, DataGridLength length)
    {
        ColumnWidths[columnId] = Prefs.ToColumnWidthConfig(length);
    }

    /// <summary>
    /// 将当前列宽配置持久化到偏好设置文件
    /// </summary>
    public void SaveColumnWidths()
    {
        Prefs.SaveColumnWidths(ColumnWidths);
    }
}

/// <summary>
/// Filter Bar 上展示的一个激活筛选条件。
/// </summary>
public record FilterChip(FilterChipKind Kind, string Name);

/// <summary>
/// Filter Bar 的 SR 筛选下拉项。
/// </summary>
public record SampleRateFilterOption(string Display, int? Rate);

/// <summary>
/// 排序菜单项（DB 字段 key + 显示名）。
/// </summary>
public record SortOption(string Key, string Display);

/// <summary>
/// 筛选 chip 的来源类型。
/// </summary>
public enum FilterChipKind
{
    Category,
    Tag,
}
