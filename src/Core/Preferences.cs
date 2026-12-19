using Newtonsoft.Json;

namespace OCES.Resonance.Core;

/// <summary>
/// 应用偏好设置数据模型，由 <see cref="PreferencesManager"/> 统一管理生命周期。
/// 每个顶级模块（Core / GUI / CLI）只读写自己对应的 section。
/// </summary>
public class Preferences
{
    public string Version { get; set; } = "0.0.2";

    public DatabaseSettings Database { get; set; } = new();

    public GuiSettings Gui { get; set; } = new();

    public CliSettings Cli { get; set; } = new();

    /// <summary>
    /// 向后兼容的便捷访问器，指向 <c>Database.DatabasePaths[0]</c>。
    /// 现有 Core 层代码（Database.cs、测试）无需修改。
    /// 不序列化到 JSON，避免与 Database.DatabasePaths 重复。
    /// </summary>
    [JsonIgnore]
    public string DatabasePath
    {
        get => Database.DatabasePaths.Count > 0 ? Database.DatabasePaths[0] : string.Empty;
        set
        {
            if (string.IsNullOrEmpty(value)) return;
            if (Database.DatabasePaths.Count == 0)
                Database.DatabasePaths.Add(value);
            else
                Database.DatabasePaths[0] = value;
        }
    }

    // ── 嵌套类型 ──────────────────────────────────────────

    public class DatabaseSettings
    {
        public List<string> DatabasePaths { get; set; } = new();
    }

    public class GuiSettings
    {
        public AudioEngineSettings AudioEngine { get; set; } = new();
        public string Language { get; set; } = "zh-CN";
        public string Theme { get; set; } = "default(dark)";
        public Dictionary<string, ColumnWidthConfig> ColumnWidths { get; set; } = new();
    }

    public class AudioEngineSettings
    {
        public int SampleRate { get; set; } = 48000;
        public int BufferSize { get; set; } = 512;
        public string OutputDevice { get; set; } = string.Empty;
    }

    public class CliSettings
    {
        // 未来 CLI 相关配置
    }

    /// <summary>
    /// DataGrid 列宽配置。Key 为 ColumnId（AudioFileMeta 属性名）。
    /// </summary>
    public class ColumnWidthConfig
    {
        public double Width { get; set; }
        public string Unit { get; set; } = "Pixel";

        public ColumnWidthConfig() { }

        public ColumnWidthConfig(double width, string unit = "Pixel")
        {
            Width = width;
            Unit = unit;
        }

        public ColumnWidthConfig(ColumnWidthConfig other)
        {
            Width = other.Width;
            Unit = other.Unit;
        }
    }
}
