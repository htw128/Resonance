using System.Globalization;
using ATL;
using Blake3;

namespace OCES.Resonance.Core;

/// <summary>
/// 音频元数据读取器，使用 ATL 库读取音频文件的技术参数和元数据
/// </summary>
public class AudioMetadataReader
{
    /// <summary>
    /// 从音频文件读取元数据
    /// </summary>
    /// <param name="audioFile">音频文件路径</param>
    /// <returns>音频元数据对象</returns>
    public AudioFileMeta ReadMetadata(FileInfo audioFile)
    {
        if (!audioFile.Exists)
        {
            throw new FileNotFoundException($"文件不存在：{audioFile}");
        }

        Track track = new(audioFile.FullName);

        // 映射 ATL 元数据到 AudioFileMeta
        AudioFileMeta meta = new()
        {
            // 必备条目
            Id = 0, // 自增 ID，由数据库生成
            UniqueId = Guid.NewGuid().ToString(),
            Fingerprint = CalculateFingerprint(audioFile.FullName),
            Path = audioFile.FullName,
            Filename = audioFile.Name,
            Folder = audioFile.Directory?.Name ?? string.Empty,
            Directory = audioFile.DirectoryName ?? string.Empty,
            Duration = track.DurationMs / 1000,
            BitDepth = track.BitDepth,
            Channels = track.ChannelsArrangement.NbChannels,
            SampleRate = track.SampleRate,
            Type = audioFile.Extension.TrimStart('.').ToUpperInvariant(),
            DateAdded = DateTime.Now,
            LastWriteTime = audioFile.LastWriteTime,
            CreationTime = audioFile.CreationTime,

            // 可选条目
            Artist          = track.Artist,
            Artwork         = track.EmbeddedPictures?.FirstOrDefault()?.PictureData,
            Bpm             = track.BPM > 0 ? track.BPM : null,
            Category        = GetField(track, "ixml.ASWG.category",     "ixml.USER.CATEGORY"),
            CatId           = GetField(track, "ixml.ASWG.catId",        "ixml.USER.CATID"),
            CdTitle         = track.Album,
            ChannelLayout   = track.ChannelsArrangement?.ToString() ?? string.Empty,
            Composer        = track.Composer,
            Copyright       = track.Copyright,
            Description     = track.Comment,
            DiskNumber      = track.DiscNumber,
            FxName          = GetField(track, "ixml.USER.FXNAME"),
            Genre           = track.Genre,
            Group           = track.Group,
            Keywords        = GetField(track, "ixml.USER.KEYWORDS"),
            Library         = GetField(track, "ixml.ASWG.library",      "ixml.USER.LIBRARY"),
            Manufacturer    = GetField(track, "ixml.USER.MANUFACTURER"),
            MicPerspective  = GetField(track, "USER.MICPERSPECTIVE"),
            Notes           = GetField(track, "ixml.ASWG.notes",        "ixml.USER.NOTES"),
            Publisher       = track.Publisher,
            Rating          = ParseRating(GetField(track, "USER.RATING")),
            ReleaseDate     = track.OriginalReleaseDate,
            Subcategory     = GetField(track, "USER.SUBCATEGORY", "ASWG.subCategory"),
            TrackNumber     = track.TrackNumber,
            TrackTitle      = track.Title,
            TrackYear       = track.Year,
            
            
            // BWF 特定字段 (通过附加数据获取)
            BwfCodingHistory = GetField(track, "bext.coding_history"),
            BwfOriginator    = GetField(track, "bext.originator"),
            BwfOriginatorRef = GetField(track, "bext.originatorRef"),
            Scene            = GetField(track, "bext.scene", "ixml.USER.SCENE"),
            Take             = GetField(track, "bext.take", "ixml.USER.TAKE"),
        };

        // 从结构化 iXML 字段拼接 Tags
        List<string> tags = [];
        void AddTag(string? value) { if (!string.IsNullOrWhiteSpace(value)) tags.Add(value.Trim()); }
        AddTag(meta.Category);
        AddTag(meta.Subcategory);
        AddTag(meta.CatId);
        AddTag(meta.CategoryFull);
        AddTag(meta.Genre);
        meta.Tags = tags.Distinct(StringComparer.OrdinalIgnoreCase).Any()
            ? string.Join(", ", tags.Distinct(StringComparer.OrdinalIgnoreCase))
            : null;

        return meta;
    }

    /// <summary>
    /// 从 AdditionalFields 中按优先级获取字段值。
    /// 返回第一个存在且非空的 value，全部未命中返回 null。
    /// </summary>
    static string? GetField(Track track, params string[] fieldNames)
    {
        if (track.AdditionalFields is null) return null;

        foreach (string name in fieldNames)
        {
            if (track.AdditionalFields.TryGetValue(name, out string? field)
                && !string.IsNullOrEmpty(field))
            {
                return field;
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// 将 ATL AdditionalFields 中的 Rating 字符串解析为 uint?
    /// 支持整数（"3"）和浮点（"0.000000"）两种格式
    /// 输入为空或无法解析时返回 null
    /// </summary>
    static uint? ParseRating(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return null;

        if (double.TryParse(rawValue, 
                NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, 
                out double value))
        {
            if (value is < 0 or > uint.MaxValue)
                return null;

            return (uint)Math.Round(value);
        }

        return null;
    }

    /// <summary>
    /// 计算文件 BLAKE3 指纹
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>BLAKE3 哈希值（64字符十六进制字符串）</returns>
    static string CalculateFingerprint(string filePath)
    {
        byte[] fileBytes = File.ReadAllBytes(filePath);
        return Hasher.Hash(fileBytes).ToString().ToLowerInvariant();
    }
}
