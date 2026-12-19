using CommunityToolkit.Mvvm.ComponentModel;

namespace GUI.ViewModels;

/// <summary>
/// 元数据字段类型，决定 DataTemplate 中使用哪种控件渲染
/// </summary>
public enum MetadataFieldType
{
    /// <summary>只读文本（Tech Info 区块）</summary>
    ReadOnly,
    /// <summary>文本输入框（字符串字段）</summary>
    Text,
    /// <summary>数值输入框（int?/double?）</summary>
    Number,
    /// <summary>多行文本（coding_history 等长文本）</summary>
    MultilineText,
    /// <summary>复选框（is_edited/is_split 等 0/1 布尔字段）</summary>
    Bool,
    /// <summary>日期选择器（release_date 等 DateTime? 字段）</summary>
    Date,
    /// <summary>星级按钮（rating）</summary>
    Rating,
}

/// <summary>
/// 统一元数据字段视图模型，封装标签、值、可见性与同步回写逻辑。
/// 每个 AudioFileMeta 字段对应一个 MetadataFieldVm 实例。
/// </summary>
public partial class MetadataFieldVm : ViewModelBase
{
    /// <summary>本地化 key（如 "Bpm"）</summary>
    public string Key { get; }

    /// <summary>分组 key（如 "GroupCategory"）</summary>
    public string Group { get; }

    /// <summary>字段类型，决定渲染控件</summary>
    public MetadataFieldType FieldType { get; }

    /// <summary>本地化标签（构造时取一次，不支持运行时切换）</summary>
    public string Label { get; }

    /// <summary>字段值（字符串表示，TextBox 双向绑定）</summary>
    [ObservableProperty] string _value = string.Empty;

    /// <summary>用户通过「添加字段」入口主动揭示后置 true；文件切换时重置为 false</summary>
    [ObservableProperty] bool _isUserRevealed;

    /// <summary>是否有值：字符串非空白即为有值</summary>
    public bool HasValue => !string.IsNullOrWhiteSpace(Value);

    /// <summary>是否可见：有值 或 用户主动揭示</summary>
    public bool IsVisible => HasValue || IsUserRevealed;

    /// <summary>是否为 TextBox 类控件（Text/Number/MultilineText）</summary>
    public bool IsTextBox => FieldType is MetadataFieldType.Text
                             or MetadataFieldType.Number
                             or MetadataFieldType.MultilineText;

    /// <summary>是否为多行文本</summary>
    public bool IsMultiline => FieldType == MetadataFieldType.MultilineText;

    /// <summary>是否为 CheckBox</summary>
    public bool IsBool => FieldType == MetadataFieldType.Bool;

    /// <summary>是否为 DatePicker</summary>
    public bool IsDate => FieldType == MetadataFieldType.Date;

    /// <summary>是否为星级按钮</summary>
    public bool IsRating => FieldType == MetadataFieldType.Rating;

    /// <summary>是否为只读</summary>
    public bool IsReadOnly => FieldType == MetadataFieldType.ReadOnly;

    /// <summary>
    /// 布尔值（CheckBox 绑定用）。true=1，false=0，null=未设置。
    /// </summary>
    public bool? BoolValue
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Value)) return null;
            if (Value == "1" || Value.Equals("是", StringComparison.OrdinalIgnoreCase)) return true;
            if (Value == "0" || Value.Equals("否", StringComparison.OrdinalIgnoreCase)) return false;
            return null;
        }
        set
        {
            string newVal = value switch
            {
                true => "1",
                false => "0",
                null => string.Empty,
            };
            if (Value != newVal)
            {
                Value = newVal;
            }
        }
    }

    /// <summary>
    /// 评分值（星级按钮绑定用）。
    /// </summary>
    public uint RatingValue
    {
        get => uint.TryParse(Value, out uint r) ? r : 0;
        set
        {
            string newVal = value.ToString();
            if (Value != newVal)
            {
                Value = newVal;
            }
        }
    }

    /// <summary>值变更时同步回 AudioFileMeta + 持久化的回调</summary>
    readonly Action<string?>? _syncBack;

    /// <summary>
    /// 构造元数据字段视图模型
    /// </summary>
    /// <param name="key">本地化 key</param>
    /// <param name="group">分组 key</param>
    /// <param name="fieldType">字段类型</param>
    /// <param name="initialValue">初始值（字符串表示）</param>
    /// <param name="syncBack">值变更回调，参数为 null 表示清空</param>
    public MetadataFieldVm(string key, string group, MetadataFieldType fieldType,
        string initialValue, Action<string?>? syncBack = null)
    {
        Key = key;
        Group = group;
        FieldType = fieldType;
        Label = Loc[key];
        _value = initialValue;
        _syncBack = syncBack;
    }

    /// <summary>
    /// 值变更时触发同步回写 + 可见性通知
    /// </summary>
    partial void OnValueChanged(string value)
    {
        OnPropertyChanged(nameof(HasValue));
        OnPropertyChanged(nameof(IsVisible));
        OnPropertyChanged(nameof(BoolValue));
        OnPropertyChanged(nameof(RatingValue));
        _syncBack?.Invoke(string.IsNullOrWhiteSpace(value) ? null : value);
    }

    partial void OnIsUserRevealedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsVisible));
    }
}
