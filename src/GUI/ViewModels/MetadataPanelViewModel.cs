using System.Collections.ObjectModel;
using System.Globalization;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GUI.Converters;
using GUI.Services;
using OCES.Resonance.Core;

namespace GUI.ViewModels;

public partial class MetadataPanelViewModel : ViewModelBase
{
    readonly SyncChannel _channel;
    CancellationTokenSource? _loadCts;

    [ObservableProperty] AudioFileMeta? _currentFile;
    [ObservableProperty] bool _hasFile;

    // Tag chip 列表
    public ObservableCollection<string> TagChips { get; } = new();
    [ObservableProperty] bool _isAddingTag;
    [ObservableProperty] string _newTagText = string.Empty;
    public HorizontalAlignment TagPosition
    {
        get
        {
            return OperatingSystem.IsMacOS() || OperatingSystem.IsLinux()
                ? HorizontalAlignment.Left
                : HorizontalAlignment.Right;
        }
    }

    // Artwork
    [ObservableProperty] bool _hasArtwork;
    [ObservableProperty] bool _isArtworkLoading;
    [ObservableProperty] Bitmap? _artworkBitmap;

    // Tech Info 字段（只读）
    public ObservableCollection<MetadataFieldVm> TechInfoFields { get; } = new();

    // BWF/iXML 分组字段（可编辑）
    public ObservableCollection<MetadataFieldVm> CategoryFields { get; } = new();
    public ObservableCollection<MetadataFieldVm> PersonnelFields { get; } = new();
    public ObservableCollection<MetadataFieldVm> RecordingFields { get; } = new();
    public ObservableCollection<MetadataFieldVm> WorkFields { get; } = new();
    public ObservableCollection<MetadataFieldVm> StatusFields { get; } = new();
    public ObservableCollection<MetadataFieldVm> NotesFields { get; } = new();
    public ObservableCollection<MetadataFieldVm> UserFields { get; } = new();

    /// <summary>
    /// 当前所有可编辑分组，用于「添加字段」弹窗遍历。
    /// </summary>
    ObservableCollection<MetadataFieldVm>[] AllEditableGroups =>
        [CategoryFields, PersonnelFields, RecordingFields, WorkFields, StatusFields, NotesFields, UserFields];

    public MetadataPanelViewModel(SyncChannel channel)
    {
        _channel = channel;

        _channel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SyncChannel.SelectedFile))
            {
                LoadFile(_channel.SelectedFile);
            }
        };
    }

    void LoadFile(AudioFileMeta? file)
    {
        if (ReferenceEquals(file, CurrentFile)) return;

        // 列表刷新（RequestRefresh）后 SelectedFile 会换成 Dapper 重查的新实例（Id 相同）。
        // 此时只换引用、不重建字段，避免打断正在编辑的控件与焦点导航。
        if (file != null && CurrentFile != null && file.Id == CurrentFile.Id)
        {
            CurrentFile = file;
            return;
        }

        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;

        CurrentFile = file;
        if (file == null)
        {
            HasFile = false;
            IsAddingTag = false;
            NewTagText = string.Empty;
            HasArtwork = false;
            IsArtworkLoading = false;
            ArtworkBitmap = null;
            ClearAllFields();
            SyncTagChips(string.Empty);
            return;
        }

        HasFile = true;
        IsAddingTag = false;
        NewTagText = string.Empty;

        HasArtwork = file.ArtworkFingerprint != null;
        IsArtworkLoading = HasArtwork;
        ArtworkBitmap = null;

        SyncTagChips(file.Tags ?? string.Empty);
        BuildAllFields(file);

        _loadCts = new CancellationTokenSource();
        LoadFromFileSystemAsync(file, _loadCts.Token);
    }

    /// <summary>
    /// 异步从磁盘读取文件大小和封面图片，避免磁盘休眠或慢速磁盘阻塞 UI 线程。
    /// </summary>
    async void LoadFromFileSystemAsync(AudioFileMeta file, CancellationToken token)
    {
        string filePath = file.Path;
        string? artworkFingerprint = file.ArtworkFingerprint;

        try
        {
            string fileSizeResult = await Task.Run(() =>
            {
                try
                {
                    FileInfo fi = new(filePath);
                    long size = fi.Exists ? fi.Length : 0;
                    return ValueConverters.FileSizeFormat.Convert(size, typeof(string), null, CultureInfo.CurrentCulture) as string ?? "--";
                }
                catch
                {
                    return "--";
                }
            }, token);

            if (token.IsCancellationRequested) return;
            // 更新 TechInfoFields 中的 FileSize 条目
            MetadataFieldVm? fileSizeField = TechInfoFields.FirstOrDefault(f => f.Key == "FileSizeLabel");
            if (fileSizeField != null)
            {
                fileSizeField.Value = fileSizeResult;
            }

            if (artworkFingerprint != null)
            {
                Bitmap? artworkResult = await Task.Run(() =>
                {
                    try
                    {
                        byte[]? data = Database.GetArtworkData(artworkFingerprint);
                        if (data != null)
                        {
                            using MemoryStream ms = new(data);
                            return new Bitmap(ms);
                        }
                    }
                    catch
                    {
                    }
                    return null;
                }, token);

                if (token.IsCancellationRequested) return;
                ArtworkBitmap = artworkResult;
                IsArtworkLoading = false;
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    #region 字段构建

    void ClearAllFields()
    {
        TechInfoFields.Clear();
        foreach (var group in AllEditableGroups)
            group.Clear();
    }

    void BuildAllFields(AudioFileMeta f)
    {
        ClearAllFields();
        BuildTechInfoFields(f);
        BuildCategoryFields(f);
        BuildPersonnelFields(f);
        BuildRecordingFields(f);
        BuildWorkFields(f);
        BuildStatusFields(f);
        BuildNotesFields(f);
        BuildUserFields(f);
    }

    /// <summary>
    /// 落库当前文件并请求 FileListView 刷新。
    /// 由 TextBox 的 LostFocus、CheckBox/Rating 的变更回调等提交时机调用（UI 线程同步执行）。
    /// </summary>
    public void SaveField()
    {
        if (CurrentFile == null) return;
        Database.UpdateEntry(CurrentFile);
        _channel.RequestRefresh();
    }

    void BuildTechInfoFields(AudioFileMeta f)
    {
        TechInfoFields.Add(new MetadataFieldVm("DurationLabel", "TechInfo", MetadataFieldType.ReadOnly,
            f.Duration.ToString("F2") + " s"));
        TechInfoFields.Add(new MetadataFieldVm("SampleRateLabel", "TechInfo", MetadataFieldType.ReadOnly,
            f.SampleRate.ToString("F0") + " Hz"));
        TechInfoFields.Add(new MetadataFieldVm("BitDepthLabel", "TechInfo", MetadataFieldType.ReadOnly,
            f.BitDepth + " bit"));
        TechInfoFields.Add(new MetadataFieldVm("ChannelsLabel", "TechInfo", MetadataFieldType.ReadOnly,
            f.Channels.ToString()));
        TechInfoFields.Add(new MetadataFieldVm("FormatLabel", "TechInfo", MetadataFieldType.ReadOnly,
            f.Type));
        TechInfoFields.Add(new MetadataFieldVm("FileSizeLabel", "TechInfo", MetadataFieldType.ReadOnly,
            "--")); // 异步加载后更新
        TechInfoFields.Add(new MetadataFieldVm("DateAddedColon", "TechInfo", MetadataFieldType.ReadOnly,
            f.DateAdded.ToString("yyyy-MM-dd HH:mm")));
        TechInfoFields.Add(new MetadataFieldVm("LastWriteTime", "TechInfo", MetadataFieldType.ReadOnly,
            f.LastWriteTime.ToString("yyyy-MM-dd HH:mm")));
        TechInfoFields.Add(new MetadataFieldVm("CreationTime", "TechInfo", MetadataFieldType.ReadOnly,
            f.CreationTime.ToString("yyyy-MM-dd HH:mm")));
    }

    void BuildCategoryFields(AudioFileMeta f)
    {
        CategoryFields.Add(new MetadataFieldVm("Category", "GroupCategory", MetadataFieldType.Text,
            f.Category ?? "", v => { CurrentFile!.Category = v; }));
        CategoryFields.Add(new MetadataFieldVm("Subcategory", "GroupCategory", MetadataFieldType.Text,
            f.Subcategory ?? "", v => { CurrentFile!.Subcategory = v; }));
        CategoryFields.Add(new MetadataFieldVm("CatId", "GroupCategory", MetadataFieldType.Text,
            f.CatId ?? "", v => { CurrentFile!.CatId = v; }));
        CategoryFields.Add(new MetadataFieldVm("CategoryFull", "GroupCategory", MetadataFieldType.Text,
            f.CategoryFull ?? "", v => { CurrentFile!.CategoryFull = v; }));
        CategoryFields.Add(new MetadataFieldVm("Genre", "GroupCategory", MetadataFieldType.Text,
            f.Genre ?? "", v => { CurrentFile!.Genre = v; }));
        CategoryFields.Add(new MetadataFieldVm("Style", "GroupCategory", MetadataFieldType.Text,
            f.Style ?? "", v => { CurrentFile!.Style = v; }));
        CategoryFields.Add(new MetadataFieldVm("Mood", "GroupCategory", MetadataFieldType.Text,
            f.Mood ?? "", v => { CurrentFile!.Mood = v; }));
        CategoryFields.Add(new MetadataFieldVm("Keywords", "GroupCategory", MetadataFieldType.Text,
            f.Keywords ?? "", v => { CurrentFile!.Keywords = v; }));
        CategoryFields.Add(new MetadataFieldVm("Bpm", "GroupCategory", MetadataFieldType.Number,
            f.Bpm?.ToString("F1") ?? "", v => { CurrentFile!.Bpm = double.TryParse(v, out double d) ? d : null; }));
        CategoryFields.Add(new MetadataFieldVm("FrameRate", "GroupCategory", MetadataFieldType.Text,
            f.FrameRate ?? "", v => { CurrentFile!.FrameRate = v; }));
        CategoryFields.Add(new MetadataFieldVm("Timecode", "GroupCategory", MetadataFieldType.Number,
            f.Timecode?.ToString() ?? "", v => { CurrentFile!.Timecode = int.TryParse(v, out int i) ? i : null; }));
    }

    void BuildPersonnelFields(AudioFileMeta f)
    {
        PersonnelFields.Add(new MetadataFieldVm("Artist", "GroupPersonnel", MetadataFieldType.Text,
            f.Artist ?? "", v => { CurrentFile!.Artist = v; }));
        PersonnelFields.Add(new MetadataFieldVm("Composer", "GroupPersonnel", MetadataFieldType.Text,
            f.Composer ?? "", v => { CurrentFile!.Composer = v; }));
        PersonnelFields.Add(new MetadataFieldVm("Designer", "GroupPersonnel", MetadataFieldType.Text,
            f.Designer ?? "", v => { CurrentFile!.Designer = v; }));
        PersonnelFields.Add(new MetadataFieldVm("Recordist", "GroupPersonnel", MetadataFieldType.Text,
            f.Recordist ?? "", v => { CurrentFile!.Recordist = v; }));
        PersonnelFields.Add(new MetadataFieldVm("Publisher", "GroupPersonnel", MetadataFieldType.Text,
            f.Publisher ?? "", v => { CurrentFile!.Publisher = v; }));
        PersonnelFields.Add(new MetadataFieldVm("Manufacturer", "GroupPersonnel", MetadataFieldType.Text,
            f.Manufacturer ?? "", v => { CurrentFile!.Manufacturer = v; }));
        PersonnelFields.Add(new MetadataFieldVm("Originator", "GroupPersonnel", MetadataFieldType.Text,
            f.BwfOriginator ?? "", v => { CurrentFile!.BwfOriginator = v; }));
        PersonnelFields.Add(new MetadataFieldVm("OriginatorRef", "GroupPersonnel", MetadataFieldType.Text,
            f.BwfOriginatorRef ?? "", v => { CurrentFile!.BwfOriginatorRef = v; }));
    }

    void BuildRecordingFields(AudioFileMeta f)
    {
        RecordingFields.Add(new MetadataFieldVm("Microphone", "GroupRecording", MetadataFieldType.Text,
            f.Microphone ?? "", v => { CurrentFile!.Microphone = v; }));
        RecordingFields.Add(new MetadataFieldVm("MicPerspective", "GroupRecording", MetadataFieldType.Text,
            f.MicPerspective ?? "", v => { CurrentFile!.MicPerspective = v; }));
        RecordingFields.Add(new MetadataFieldVm("Location", "GroupRecording", MetadataFieldType.Text,
            f.Location ?? "", v => { CurrentFile!.Location = v; }));
        RecordingFields.Add(new MetadataFieldVm("GroupField", "GroupRecording", MetadataFieldType.Text,
            f.Group ?? "", v => { CurrentFile!.Group = v; }));
        RecordingFields.Add(new MetadataFieldVm("Markers", "GroupRecording", MetadataFieldType.Text,
            f.Markers ?? "", v => { CurrentFile!.Markers = v; }));
        RecordingFields.Add(new MetadataFieldVm("ChannelLayout", "GroupRecording", MetadataFieldType.Text,
            f.ChannelLayout ?? "", v => { CurrentFile!.ChannelLayout = v; }));
        RecordingFields.Add(new MetadataFieldVm("FxName", "GroupRecording", MetadataFieldType.Text,
            f.FxName ?? "", v => { CurrentFile!.FxName = v; }));
        RecordingFields.Add(new MetadataFieldVm("Copyright", "GroupRecording", MetadataFieldType.Text,
            f.Copyright ?? "", v => { CurrentFile!.Copyright = v; }));
        RecordingFields.Add(new MetadataFieldVm("CodingHistory", "GroupRecording", MetadataFieldType.MultilineText,
            f.BwfCodingHistory ?? "", v => { CurrentFile!.BwfCodingHistory = v; }));
    }

    void BuildWorkFields(AudioFileMeta f)
    {
        WorkFields.Add(new MetadataFieldVm("ProjectName", "GroupWork", MetadataFieldType.Text,
            f.ProjectName ?? "", v => { CurrentFile!.ProjectName = v; }));
        WorkFields.Add(new MetadataFieldVm("Library", "GroupWork", MetadataFieldType.Text,
            f.Library ?? "", v => { CurrentFile!.Library = v; }));
        WorkFields.Add(new MetadataFieldVm("CdTitle", "GroupWork", MetadataFieldType.Text,
            f.CdTitle ?? "", v => { CurrentFile!.CdTitle = v; }));
        WorkFields.Add(new MetadataFieldVm("TrackTitle", "GroupWork", MetadataFieldType.Text,
            f.TrackTitle ?? "", v => { CurrentFile!.TrackTitle = v; }));
        WorkFields.Add(new MetadataFieldVm("TrackNumber", "GroupWork", MetadataFieldType.Number,
            f.TrackNumber?.ToString() ?? "", v => { CurrentFile!.TrackNumber = int.TryParse(v, out int i) ? i : null; }));
        WorkFields.Add(new MetadataFieldVm("DiskNumber", "GroupWork", MetadataFieldType.Number,
            f.DiskNumber?.ToString() ?? "", v => { CurrentFile!.DiskNumber = int.TryParse(v, out int i) ? i : null; }));
        WorkFields.Add(new MetadataFieldVm("Episode", "GroupWork", MetadataFieldType.Text,
            f.Episode ?? "", v => { CurrentFile!.Episode = v; }));
        WorkFields.Add(new MetadataFieldVm("Scene", "GroupWork", MetadataFieldType.Text,
            f.Scene ?? "", v => { CurrentFile!.Scene = v; }));
        WorkFields.Add(new MetadataFieldVm("Take", "GroupWork", MetadataFieldType.Text,
            f.Take ?? "", v => { CurrentFile!.Take = v; }));
        WorkFields.Add(new MetadataFieldVm("Tape", "GroupWork", MetadataFieldType.Text,
            f.Tape ?? "", v => { CurrentFile!.Tape = v; }));
        WorkFields.Add(new MetadataFieldVm("CueNumber", "GroupWork", MetadataFieldType.Number,
            f.CueNumber?.ToString() ?? "", v => { CurrentFile!.CueNumber = int.TryParse(v, out int i) ? i : null; }));
        WorkFields.Add(new MetadataFieldVm("SyncPoint", "GroupWork", MetadataFieldType.Number,
            f.SyncPoint?.ToString() ?? "", v => { CurrentFile!.SyncPoint = int.TryParse(v, out int i) ? i : null; }));
        WorkFields.Add(new MetadataFieldVm("ReleaseDate", "GroupWork", MetadataFieldType.Date,
            f.ReleaseDate?.ToString("yyyy-MM-dd") ?? "", v => { CurrentFile!.ReleaseDate = DateTime.TryParse(v, out DateTime d) ? d : null; SaveField(); }));
        WorkFields.Add(new MetadataFieldVm("TrackYear", "GroupWork", MetadataFieldType.Number,
            f.TrackYear?.ToString() ?? "", v => { CurrentFile!.TrackYear = int.TryParse(v, out int i) ? i : null; }));
    }

    void BuildStatusFields(AudioFileMeta f)
    {
        StatusFields.Add(new MetadataFieldVm("IsEdited", "GroupStatus", MetadataFieldType.Bool,
            f.IsEdited?.ToString() ?? "", v => { CurrentFile!.IsEdited = v == "1" ? 1 : (v == "0" ? 0 : null); SaveField(); }));
        StatusFields.Add(new MetadataFieldVm("IsSplit", "GroupStatus", MetadataFieldType.Bool,
            f.IsSplit?.ToString() ?? "", v => { CurrentFile!.IsSplit = v == "1" ? 1 : (v == "0" ? 0 : null); SaveField(); }));
    }

    void BuildNotesFields(AudioFileMeta f)
    {
        NotesFields.Add(new MetadataFieldVm("Description", "GroupNotes", MetadataFieldType.Text,
            f.Description ?? "", v => { CurrentFile!.Description = v; }));
        NotesFields.Add(new MetadataFieldVm("Notes", "GroupNotes", MetadataFieldType.Text,
            f.Notes ?? "", v => { CurrentFile!.Notes = v; }));
        NotesFields.Add(new MetadataFieldVm("Comments", "GroupNotes", MetadataFieldType.Text,
            f.Comments ?? "", v => { CurrentFile!.Comments = v; }));
        NotesFields.Add(new MetadataFieldVm("Rating", "GroupNotes", MetadataFieldType.Rating,
            f.Rating?.ToString() ?? "", v => { CurrentFile!.Rating = uint.TryParse(v, out uint r) ? r : null; SaveField(); }));
    }

    void BuildUserFields(AudioFileMeta f)
    {
        UserFields.Add(new MetadataFieldVm("User1", "GroupUser", MetadataFieldType.Text,
            f.User1 ?? "", v => { CurrentFile!.User1 = v; }));
        UserFields.Add(new MetadataFieldVm("User2", "GroupUser", MetadataFieldType.Text,
            f.User2 ?? "", v => { CurrentFile!.User2 = v; }));
        UserFields.Add(new MetadataFieldVm("User3", "GroupUser", MetadataFieldType.Text,
            f.User3 ?? "", v => { CurrentFile!.User3 = v; }));
        UserFields.Add(new MetadataFieldVm("User4", "GroupUser", MetadataFieldType.Text,
            f.User4 ?? "", v => { CurrentFile!.User4 = v; }));
        UserFields.Add(new MetadataFieldVm("User5", "GroupUser", MetadataFieldType.Text,
            f.User5 ?? "", v => { CurrentFile!.User5 = v; }));
        UserFields.Add(new MetadataFieldVm("User6", "GroupUser", MetadataFieldType.Text,
            f.User6 ?? "", v => { CurrentFile!.User6 = v; }));
        UserFields.Add(new MetadataFieldVm("User7", "GroupUser", MetadataFieldType.Text,
            f.User7 ?? "", v => { CurrentFile!.User7 = v; }));
        UserFields.Add(new MetadataFieldVm("User8", "GroupUser", MetadataFieldType.Text,
            f.User8 ?? "", v => { CurrentFile!.User8 = v; }));
    }

    /// <summary>
    /// 返回指定分组中当前隐藏的字段（无值且未被用户揭示），供「添加字段」弹窗使用。
    /// </summary>
    public List<MetadataFieldVm> GetHiddenFields(ObservableCollection<MetadataFieldVm> group)
    {
        return group.Where(f => !f.HasValue && !f.IsUserRevealed).ToList();
    }

    /// <summary>
    /// 按分组名称获取对应的字段集合，供「添加字段」弹窗使用。
    /// </summary>
    public ObservableCollection<MetadataFieldVm>? GetGroupByName(string groupName)
    {
        return groupName switch
        {
            "Category" => CategoryFields,
            "Personnel" => PersonnelFields,
            "Recording" => RecordingFields,
            "Work" => WorkFields,
            "Status" => StatusFields,
            "Notes" => NotesFields,
            "User" => UserFields,
            _ => null,
        };
    }

    /// <summary>
    /// 揭示指定字段（用户点击「添加字段」后调用）。
    /// </summary>
    [RelayCommand]
    void RevealField(MetadataFieldVm field)
    {
        field.IsUserRevealed = true;
    }

    /// <summary>
    /// 设置评分（星级按钮用）。
    /// XAML 的 CommandParameter 恒为字符串，故参数用 string 接收后解析，
    /// 避免 RelayCommand&lt;uint&gt; 的 CanExecute 因类型不匹配禁用按钮。
    /// </summary>
    [RelayCommand]
    void SetRating(string rating)
    {
        if (!uint.TryParse(rating, out uint parsed)) return;
        MetadataFieldVm? ratingField = NotesFields.FirstOrDefault(f => f.FieldType == MetadataFieldType.Rating);
        if (ratingField == null) return;

        // 点击当前星级再点一次 → 清零
        ratingField.RatingValue = ratingField.RatingValue == parsed ? 0 : parsed;
    }

    #endregion

    #region Tags

    void SyncTagChips(string tagsText)
    {
        TagChips.Clear();
        if (!string.IsNullOrWhiteSpace(tagsText))
        {
            foreach (string tag in tagsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                TagChips.Add(tag);
            }
        }
    }

    void RebuildTagsTextAndSave()
    {
        if (CurrentFile == null) return;
        string tagsText = string.Join(", ", TagChips);
        CurrentFile.Tags = tagsText;
        Database.UpdateEntry(CurrentFile);
        _channel.RequestRefresh();
    }

    [RelayCommand]
    void StartAddTag()
    {
        IsAddingTag = true;
        NewTagText = string.Empty;
    }

    [RelayCommand]
    void ConfirmAddTag()
    {
        if (CurrentFile == null || string.IsNullOrWhiteSpace(NewTagText)) return;
        string tag = NewTagText.Trim();
        HashSet<string> existing = new(TagChips, StringComparer.OrdinalIgnoreCase);
        if (existing.Contains(tag))
        {
            IsAddingTag = false;
            NewTagText = string.Empty;
            return;
        }
        TagChips.Add(tag);
        NewTagText = string.Empty;
        IsAddingTag = false;
        RebuildTagsTextAndSave();
    }

    [RelayCommand]
    void CancelAddTag()
    {
        IsAddingTag = false;
        NewTagText = string.Empty;
    }

    [RelayCommand]
    void RemoveTag(string tag)
    {
        if (CurrentFile == null || string.IsNullOrWhiteSpace(tag)) return;
        TagChips.Remove(tag);
        RebuildTagsTextAndSave();
    }

    [RelayCommand]
    void SelectTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return;
        int idx = -1;
        for (int i = 0; i < _channel.FilterTags.Count; i++)
        {
            if (_channel.FilterTags[i].Equals(tag, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                break;
            }
        }
        if (idx >= 0)
            _channel.FilterTags.RemoveAt(idx);
        else
            _channel.FilterTags.Add(tag);
    }

    #endregion
}
