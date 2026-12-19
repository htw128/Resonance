using Avalonia.Controls;
using OCES.Resonance.Core;
using static OCES.Resonance.Core.Preferences;

namespace GUI.Services;

/// <summary>
/// GUI 层偏好设置服务。管理列宽等 GUI 特有配置，
/// 底层持久化委托给 <see cref="PreferencesManager"/>。
/// </summary>
public sealed class PreferencesService
{
    public static PreferencesService Instance { get; } = new();

    /// <summary>GUI section 的快捷访问</summary>
    public GuiSettings Gui => PreferencesManager.CurrentPreferences!.Gui;

    /// <summary>完整偏好模型的快捷访问</summary>
    public Preferences Preferences => PreferencesManager.CurrentPreferences!;

    PreferencesService() { }

    /// <summary>
    /// 列宽默认值（AXAML 中的硬编码值），作为 fallback
    /// </summary>
    public static readonly Dictionary<string, ColumnWidthConfig> DefaultColumnWidths = new()
    {
        ["Filename"] = new(320),
        ["Duration"] = new(93),
        ["SampleRate"] = new(115),
        ["Channels"] = new(90),
        ["Rating"] = new(100),
        ["Tags"] = new(1, "Star"),
    };

    /// <summary>
    /// 从偏好设置加载列宽，缺失的列使用默认值
    /// </summary>
    public Dictionary<string, ColumnWidthConfig> LoadColumnWidths()
    {
        var saved = Gui.ColumnWidths;
        return DefaultColumnWidths.ToDictionary(
            kv => kv.Key,
            kv => saved.TryGetValue(kv.Key, out ColumnWidthConfig? cfg)
                ? new ColumnWidthConfig(cfg)
                : new ColumnWidthConfig(kv.Value));
    }

    /// <summary>
    /// 将 ViewModel 中的列宽配置持久化到偏好设置
    /// </summary>
    public void SaveColumnWidths(Dictionary<string, ColumnWidthConfig> columnWidths)
    {
        Gui.ColumnWidths = new Dictionary<string, ColumnWidthConfig>(columnWidths);
        PreferencesManager.Save();
    }

    /// <summary>
    /// 根据 DataGridLength 更新单列宽度配置
    /// </summary>
    public ColumnWidthConfig ToColumnWidthConfig(DataGridLength length)
    {
        return new ColumnWidthConfig
        {
            Width = length.UnitType == DataGridLengthUnitType.Star
                ? length.Value
                : length.DisplayValue,
            Unit = length.UnitType switch
            {
                DataGridLengthUnitType.Star => "Star",
                DataGridLengthUnitType.Auto => "Auto",
                _ => "Pixel",
            }
        };
    }
}
