using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OCES.Resonance.Core;

/// <summary>
/// 偏好设置管理器，负责平台路径解析、JSON 持久化以及 <see cref="Preferences"/> 实例的生命周期管理。
/// </summary>
public static class PreferencesManager
{
    /// <summary>当前活动的偏好设置实例，<see cref="Load"/> 调用前为 null</summary>
    public static Preferences? CurrentPreferences { get; set; }

    static readonly JsonSerializerSettings JsonSettings = new()
    {
        Formatting = Formatting.Indented,
    };

    /// <summary>
    /// 加载偏好设置。先尝试从硬盘反序列化；若文件不存在则创建带平台默认路径的新实例。
    /// 自动处理旧格式（v0.0.1）到新格式（v0.0.2+）的迁移。
    /// </summary>
    public static void Load()
    {
        string preferencesPath = GetDefaultPreferencesPath();

        Preferences? loaded = TryDeserializeAndMigrate(preferencesPath);
        if (loaded != null)
        {
            CurrentPreferences = loaded;
            return;
        }

        // 文件不存在或反序列化失败 → 创建默认实例
        CurrentPreferences = new Preferences();
        CurrentPreferences.Database.DatabasePaths.Add(GetDefaultDatabaseFilePath());

        // 立即落盘
        Serialize(CurrentPreferences);
    }

    /// <summary>
    /// 将当前 <see cref="CurrentPreferences"/> 序列化到硬盘。
    /// </summary>
    public static void Save()
    {
        if (CurrentPreferences == null) return;
        Serialize(CurrentPreferences);
    }

    /// <summary>
    /// 返回数据库文件存放目录。从 <see cref="CurrentPreferences"/> 的 DatabasePaths[0]
    /// 提取父目录；未加载时返回平台默认目录。
    /// 现有代码（Database.GetConnection、测试）通过此方法获取目录后拼接 dbName。
    /// </summary>
    public static string GetDefaultDatabasePath()
    {
        // 如果已加载偏好且有数据库路径，从完整文件路径提取目录
        if (CurrentPreferences?.Database.DatabasePaths.Count > 0)
        {
            string dbFilePath = CurrentPreferences.Database.DatabasePaths[0];
            string? dir = Path.GetDirectoryName(dbFilePath);
            if (!string.IsNullOrEmpty(dir))
                return dir;
        }

        // 未加载时返回平台默认目录
        return GetPlatformDatabaseDirectory();
    }

    /// <summary>
    /// 根据运行时平台返回数据库文件的默认完整路径（含文件名）。
    /// </summary>
    public static string GetDefaultDatabaseFilePath()
    {
        return Path.Combine(GetPlatformDatabaseDirectory(), "default.rdb");
    }

    static string GetPlatformDatabaseDirectory()
    {
        if (OperatingSystem.IsMacOS())
        {
            string applicationSupport = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            DirectoryInfo databasePath = new(Path.Combine(applicationSupport, "OCES", "Resonance", "Databases"));
            if (!databasePath.Exists) Directory.CreateDirectory(databasePath.FullName);
            return databasePath.FullName;
        }

        if (OperatingSystem.IsWindows())
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            DirectoryInfo databasePath = new(Path.Combine(localAppData, "OCES", "Resonance", "Databases"));
            if (!databasePath.Exists) Directory.CreateDirectory(databasePath.FullName);
            return databasePath.FullName;
        }

        if (OperatingSystem.IsLinux())
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string xdgDataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME")
                                 ?? Path.Combine(home, ".local", "share");
            DirectoryInfo databasePath = new(Path.Combine(xdgDataHome, "Resonance", "Databases"));
            if (!databasePath.Exists) Directory.CreateDirectory(databasePath.FullName);
            return databasePath.FullName;
        }

        return string.Empty;
    }

    /// <summary>
    /// 根据运行时平台返回偏好设置 JSON 文件的完整路径。
    /// </summary>
    public static string GetDefaultPreferencesPath()
    {
        if (OperatingSystem.IsMacOS())
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(home, "Library", "Preferences", "com.oces.Resonance.json");
        }

        if (OperatingSystem.IsWindows())
        {
            string roamingAppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(roamingAppData, "OCES", "Resonance", "preferences.json");
        }

        if (OperatingSystem.IsLinux())
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string xdgConfigHome = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME")
                                   ?? Path.Combine(home, ".config");
            return Path.Combine(xdgConfigHome, "Resonance", "preferences.json");
        }

        return string.Empty;
    }

    // ── 私有方法 ──────────────────────────────────────────

    /// <summary>
    /// 尝试反序列化偏好文件，如果是旧格式（v0.0.1）则自动迁移到新格式。
    /// </summary>
    static Preferences? TryDeserializeAndMigrate(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;

            string json = File.ReadAllText(path);
            JObject root = JObject.Parse(json);

            // v0.0.2+ 格式：有 "Database" 和 "Gui" 顶层字段（PascalCase，与序列化格式一致）
            if (root.ContainsKey("Database") && root.ContainsKey("Gui"))
            {
                return root.ToObject<Preferences>(JsonSerializer.Create(JsonSettings));
            }

            // 旧格式迁移：构建新格式
            Preferences migrated = new();

            // 迁移 Core 层旧字段：DatabasePath（目录路径 → 完整文件路径）
            if (root.TryGetValue("DatabasePath", StringComparison.OrdinalIgnoreCase, out JToken? dbPath)
                && dbPath.Type == JTokenType.String)
            {
                string? val = dbPath.Value<string>();
                if (!string.IsNullOrEmpty(val))
                {
                    // 旧格式是目录路径，拼接默认数据库文件名
                    string filePath = Path.Combine(val, "default.rdb");
                    migrated.Database.DatabasePaths.Add(filePath);
                }
            }
            else
            {
                migrated.Database.DatabasePaths.Add(GetDefaultDatabaseFilePath());
            }

            // 迁移 GUI 层旧字段：Language
            if (root.TryGetValue("Language", StringComparison.OrdinalIgnoreCase, out JToken? lang)
                && lang.Type == JTokenType.String)
            {
                migrated.Gui.Language = lang.Value<string>() ?? "zh-CN";
            }

            // 迁移 GUI 层旧字段：ColumnWidths
            if (root.TryGetValue("ColumnWidths", StringComparison.OrdinalIgnoreCase, out JToken? cw)
                && cw.Type == JTokenType.Object)
            {
                var dict = cw.ToObject<Dictionary<string, Preferences.ColumnWidthConfig>>();
                if (dict != null) migrated.Gui.ColumnWidths = dict;
            }

            // 迁移后立即落盘
            Serialize(migrated);
            return migrated;
        }
        catch
        {
            return null;
        }
    }

    static bool Serialize(Preferences preferences)
    {
        try
        {
            string path = GetDefaultPreferencesPath();
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonConvert.SerializeObject(preferences, Formatting.Indented);
            File.WriteAllText(path, json);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
