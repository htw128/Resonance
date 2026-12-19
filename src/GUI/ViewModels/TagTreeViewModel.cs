using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GUI.Models;
using GUI.Services;
using OCES.Resonance.Core;

namespace GUI.ViewModels;

public partial class TagTreeViewModel : ViewModelBase
{
    readonly SyncChannel _channel;

    public ObservableCollection<DirectoryNode> DirectoryNodes { get; } = new();
    public ObservableCollection<TagTreeNode> CategoryNodes { get; } = new();
    public ObservableCollection<TagTreeNode> KeywordNodes { get; } = new();

    [ObservableProperty] DirectoryNode? _selectedDirectoryNode;

    /// <summary>
    /// 同步目录树选中态期间置位，避免 <see cref="OnSelectedDirectoryNodeChanged"/> 把
    /// 同步动作反写回通道（否则重建树时会误清空目录筛选）。
    /// </summary>
    bool _isSyncingDirectorySelection;

    public TagTreeViewModel(SyncChannel channel)
    {
        _channel = channel;
        _channel.RefreshRequested += () => LoadData();
        _channel.FilterTags.CollectionChanged += (_, _) => SyncKeywordActiveState();

        // 目录筛选也可能由其他 ViewModel 清空（如 Filter Bar 的「清除筛选」），
        // 目录树需要跟随取消选中，保持树的选中态与实际筛选条件一致。
        _channel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SyncChannel.FilterDirectory))
                SyncSelectedDirectoryNode();
        };
    }

    [RelayCommand]
    void LoadData()
    {
        try
        {
            BuildDirectoryTree();
            LoadTags();
        }
        catch (Exception)
        {
            // 数据库尚未初始化或暂无数据
        }
    }

    void BuildDirectoryTree()
    {
        // 重建树必然清空选中项（TreeView 会把 SelectedItem 置空并回写），
        // 期间禁掉回写，重建完成后按通道状态恢复选中，避免刷新动作把目录筛选清掉。
        _isSyncingDirectorySelection = true;
        try
        {
            RebuildDirectoryNodes();
        }
        finally
        {
            _isSyncingDirectorySelection = false;
        }

        SyncSelectedDirectoryNode();
    }

    void RebuildDirectoryNodes()
    {
        DirectoryNodes.Clear();
        List<(string Directory, int FileCount)> dirs;

        try
        {
            dirs = Database.GetUniqueDirectories();
        }
        catch (Exception)
        {
            return;
        }

        Dictionary<string, DirectoryNode> nodeMap = new();
        foreach ((string dir, int count) in dirs)
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;

            // 节点 Path 必须是原目录字符串的前缀（保留开头的 “/” 或盘符），
            // 否则选中节点后交给文件列表的筛选路径与数据库里的绝对目录对不上，会筛出空结果。
            List<(string Name, string Path)> segments = SplitPathSegments(dir);
            DirectoryNode? parent = null;

            foreach ((string name, string path) in segments)
            {
                if (!nodeMap.TryGetValue(path, out DirectoryNode? node))
                {
                    node = new DirectoryNode
                    {
                        Name = name,
                        Path = path,
                    };
                    nodeMap[path] = node;

                    if (parent == null)
                        DirectoryNodes.Add(node);
                    else
                        parent.Children.Add(node);
                }
                parent = node;
            }

            // 目录树按完整目录聚合，故叶子节点直接持有该目录自身的文件数
            if (parent != null)
                parent.FileCount = count;
        }
    }

    /// <summary>
    /// 把目录路径拆成逐级路径段，每段的 Path 保留原始字符串前缀（含根前缀如 “/” 或 “C:”）。
    /// 例如 “/Volumes/Audio/Drums” → (“Volumes”, “/Volumes”)、( “Audio”, “/Volumes/Audio” )、(“Drums”, “/Volumes/Audio/Drums”)。
    /// </summary>
    static List<(string Name, string Path)> SplitPathSegments(string directory)
    {
        List<(string Name, string Path)> segments = new();
        string path = directory.TrimEnd('/', '\\');
        if (path.Length == 0) return segments;

        int segmentStart = 0;
        for (int i = 0; i < path.Length; i++)
        {
            if (path[i] is not ('/' or '\\')) continue;
            if (i > segmentStart)
                segments.Add((path[segmentStart..i], path[..i]));
            segmentStart = i + 1;
        }
        if (segmentStart < path.Length)
            segments.Add((path[segmentStart..], path));

        return segments;
    }

    void LoadTags()
    {
        CategoryNodes.Clear();
        KeywordNodes.Clear();

        try
        {
            IEnumerable<string> categories = Database.GetAllCategories();
            foreach (string cat in categories)
            {
                CategoryNodes.Add(new TagTreeNode { Name = cat, Type = TagTreeNodeType.Category });
            }

            Dictionary<string, int> keywordCounts = Database.GetTagCounts();
            foreach ((string kw, int count) in keywordCounts.OrderByDescending(kv => kv.Value))
            {
                KeywordNodes.Add(new TagTreeNode { Name = kw, Type = TagTreeNodeType.Keyword, Count = count });
            }
        }
        catch (Exception)
        {
            // 数据库尚未初始化或暂无数据
        }
    }

    /// <summary>
    /// 点击关键词标签：toggle 进出 FilterTags 集合（允许共存，不清 FilterCategory）。
    /// </summary>
    [RelayCommand]
    void ToggleTag(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        int idx = -1;
        for (int i = 0; i < _channel.FilterTags.Count; i++)
        {
            if (_channel.FilterTags[i].Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                break;
            }
        }
        if (idx >= 0)
            _channel.FilterTags.RemoveAt(idx);
        else
            _channel.FilterTags.Add(name);
    }

    /// <summary>
    /// 同步 KeywordNodes 的 IsActive 高亮状态，反映 FilterTags 集合内容。
    /// </summary>
    void SyncKeywordActiveState()
    {
        HashSet<string> active = new(_channel.FilterTags, StringComparer.OrdinalIgnoreCase);
        foreach (TagTreeNode node in KeywordNodes)
            node.IsActive = active.Contains(node.Name);
    }

    partial void OnSelectedDirectoryNodeChanged(DirectoryNode? value)
    {
        if (_isSyncingDirectorySelection) return;
        _channel.FilterDirectory = value?.Path;
    }

    /// <summary>
    /// 按通道上的 <see cref="SyncChannel.FilterDirectory"/> 刷新目录树选中项；
    /// 通道值为空则取消选中，找不到对应节点也取消选中。
    /// </summary>
    void SyncSelectedDirectoryNode()
    {
        string? path = _channel.FilterDirectory;
        DirectoryNode? target = string.IsNullOrEmpty(path)
            ? null
            : FindDirectoryNode(DirectoryNodes, path);

        _isSyncingDirectorySelection = true;
        try
        {
            SelectedDirectoryNode = target;
        }
        finally
        {
            _isSyncingDirectorySelection = false;
        }
    }

    static DirectoryNode? FindDirectoryNode(IEnumerable<DirectoryNode> nodes, string path)
    {
        foreach (DirectoryNode node in nodes)
        {
            if (string.Equals(node.Path, path, StringComparison.OrdinalIgnoreCase))
                return node;

            DirectoryNode? found = FindDirectoryNode(node.Children, path);
            if (found != null) return found;
        }

        return null;
    }
}

public partial class TagTreeNode : ObservableObject
{
    public string Name { get; set; } = string.Empty;
    public TagTreeNodeType Type { get; set; }
    public int Count { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EllipseFill))]
    bool _isActive;

    IBrush? _color;
    public IBrush? Color
    {
        get
        {
            if (_color == null && !string.IsNullOrEmpty(Name))
            {
                int hash = Math.Abs(Name.GetHashCode());
                byte r = (byte)((hash & 0xFF0000) >> 16);
                byte g = (byte)((hash & 0x00FF00) >> 8);
                byte b = (byte)(hash & 0x0000FF);
                _color = new SolidColorBrush(new Color(255, r, g, b));
            }
            return _color;
        }
        set => _color = value;
    }

    public IBrush? EllipseFill => IsActive ? Color : null;

    public override string ToString() => Name;
}

public enum TagTreeNodeType
{
    Category,
    Keyword,
}
