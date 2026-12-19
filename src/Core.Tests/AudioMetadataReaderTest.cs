using System.Globalization;
using OCES.Resonance.Core;

namespace Core.Tests;

public class AudioMetadataReaderTest
{
    static readonly string _dataSourceRoot = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "../../../../../../data/source"));

    static string[] GetWavFiles(string vendor)
    {
        string dir = Path.Combine(_dataSourceRoot, vendor);
        return Directory.Exists(dir)
            ? Directory.GetFiles(dir, "*.wav", SearchOption.AllDirectories)
            : [];
    }

    static string? GetAtlTxtPath(string wavPath)
    {
        string atlPath = Path.ChangeExtension(wavPath, ".atl.txt");
        return File.Exists(atlPath) ? atlPath : null;
    }

    /// <summary>
    /// 解析 .atl.txt 文件，返回基础属性、元数据字段和额外字段的字典
    /// </summary>
    static (Dictionary<string, string> basic, Dictionary<string, string> meta, Dictionary<string, string> extra)
        ParseAtlTxt(string atlPath)
    {
        Dictionary<string, string> basic = new();
        Dictionary<string, string> meta = new();
        Dictionary<string, string> extra = new();

        string[] lines = File.ReadAllLines(atlPath);
        string section = "";

        foreach (string line in lines)
        {
            if (line.StartsWith("=== ATL Track 基础属性 ==="))
            {
                section = "basic";
                continue;
            }
            if (line.StartsWith("=== ATL 元数据字段 ==="))
            {
                section = "meta";
                continue;
            }
            if (line.StartsWith("=== ATL AdditionalFields"))
            {
                section = "extra";
                continue;
            }
            if (line.StartsWith("=== ATL AdditionalImages") || line.StartsWith("=== ATL Chapters"))
            {
                section = "";
                continue;
            }

            if (section == "extra" && line.StartsWith("["))
            {
                int eqIdx = line.IndexOf("] = ");
                if (eqIdx > 0)
                {
                    string key = line[1..eqIdx];
                    string value = line[(eqIdx + 4)..];
                    extra[key] = value;
                }
            }
            else if ((section == "basic" || section == "meta") && line.Contains(": "))
            {
                int colonIdx = line.IndexOf(": ");
                if (colonIdx > 0)
                {
                    string key = line[..colonIdx].Trim();
                    string value = line[(colonIdx + 2)..].Trim();
                    if (section == "basic")
                        basic[key] = value;
                    else
                        meta[key] = value;
                }
            }
        }

        return (basic, meta, extra);
    }

    [Fact]
    public void ReadMetadata_ShouldThrow_FileNotFoundException()
    {
        AudioMetadataReader reader = new();
        FileInfo nonExistentFile = new(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));

        Assert.Throws<FileNotFoundException>(() => reader.ReadMetadata(nonExistentFile));
    }

    /// <summary>
    /// Boom 目录的 WAV 文件应包含完整的基础技术参数和富元数据
    /// </summary>
    [Fact]
    public void ReadMetadata_ShouldPopulateAllFields_ForBoomFiles()
    {
        string[] wavFiles = GetWavFiles("Boom");
        if (wavFiles.Length == 0) return;

        AudioMetadataReader reader = new();

        foreach (string wavPath in wavFiles)
        {
            FileInfo file = new(wavPath);
            AudioFileMeta meta = reader.ReadMetadata(file);
            string? atlPath = GetAtlTxtPath(wavPath);

            // 必备条目：基础技术参数
            Assert.NotEqual(0.0, meta.Duration);
            Assert.True(meta.BitDepth > 0);
            Assert.True(meta.Channels > 0);
            Assert.True(meta.SampleRate > 0);
            Assert.Equal("WAV", meta.Type);
            Assert.Equal(wavPath, meta.Path);
            Assert.Equal(file.Name, meta.Filename);
            Assert.Equal(file.Directory?.Name, meta.Folder);
            Assert.Equal(file.DirectoryName, meta.Directory);
            Assert.NotEmpty(meta.UniqueId);
            Assert.NotEmpty(meta.Fingerprint);
            Assert.Equal(36, meta.UniqueId.Length); // UUID 格式
            Assert.Equal(64, meta.Fingerprint.Length); // BLAKE3 十六进制格式
            Assert.NotNull(meta.ChannelLayout);

            // 文件系统时间
            Assert.Equal(file.LastWriteTime, meta.LastWriteTime);
            Assert.Equal(file.CreationTime, meta.CreationTime);

            if (atlPath == null)
                continue;

            (Dictionary<string, string> basic, Dictionary<string, string> metaFields, Dictionary<string, string> extra) = ParseAtlTxt(atlPath);

            // 基础技术参数与 ATL 一致
            Assert.Equal(int.Parse(basic["DurationMs"]) / 1000.0, meta.Duration);
            Assert.Equal(int.Parse(basic["BitDepth"]), meta.BitDepth);
            Assert.Equal(int.Parse(basic["Channels"]), meta.Channels);
            Assert.Equal(int.Parse(basic["SampleRate"]), (int)meta.SampleRate);
            Assert.Equal(basic["ChannelsArrangement"], meta.ChannelLayout);

            // 标准元数据字段
            Assert.Equal(metaFields["Title"], meta.TrackTitle);
            Assert.Equal(metaFields["Artist"], meta.Artist);
            Assert.Equal(metaFields["Album"], meta.CdTitle);
            Assert.Equal(metaFields["Composer"], meta.Composer);
            Assert.Equal(metaFields["Comment"], meta.Description);
            Assert.Equal(metaFields["Publisher"], meta.Publisher);
            Assert.Equal(metaFields["Copyright"], meta.Copyright);
            Assert.Equal(metaFields["Group"], meta.Group);

            // Genre: ATL 规范字段可能与 iXML 不一致，仅做非空校验
            if (!string.IsNullOrEmpty(metaFields["Genre"]))
                Assert.Equal(metaFields["Genre"], meta.Genre);

            // TrackNumber
            if (int.TryParse(metaFields["TrackNumber"], out int trackNum) && trackNum > 0)
                Assert.Equal(trackNum, meta.TrackNumber);

            // DiskNumber
            if (int.TryParse(metaFields["DiskNumber"], out int discNum) && discNum > 0)
                Assert.Equal(discNum, meta.DiskNumber);

            // Year
            if (int.TryParse(metaFields["Year"], out int year) && year > 0)
                Assert.Equal(year, meta.TrackYear);

            // BPM
            if (int.TryParse(metaFields["BPM"], out int bpm) && bpm > 0)
                Assert.Equal((double)bpm, meta.Bpm);

            // iXML / USER 自定义字段（仅 Boom 有）
            if (extra.TryGetValue("ixml.ASWG.category", out string? cat) || extra.TryGetValue("ixml.USER.CATEGORY", out cat))
                Assert.Equal(cat, meta.Category);
            if (extra.TryGetValue("ixml.ASWG.catId", out string? catId) || extra.TryGetValue("ixml.USER.CATID", out catId))
                Assert.Equal(catId, meta.CatId);
            if (extra.TryGetValue("ixml.ASWG.library", out string? lib) || extra.TryGetValue("ixml.USER.LIBRARY", out lib))
                Assert.Equal(lib, meta.Library);
            if (extra.TryGetValue("ixml.ASWG.notes", out string? notes) || extra.TryGetValue("ixml.USER.NOTES", out notes))
                Assert.Equal(notes, meta.Notes);
            if (extra.TryGetValue("ixml.USER.FXNAME", out string? fxName))
                Assert.Equal(fxName, meta.FxName);
            if (extra.TryGetValue("ixml.USER.KEYWORDS", out string? keywords))
                Assert.Equal(keywords, meta.Keywords);

            // Tags 应从结构化字段拼接
            if (!string.IsNullOrEmpty(meta.Category) || !string.IsNullOrEmpty(meta.Subcategory) ||
                !string.IsNullOrEmpty(meta.CatId) || !string.IsNullOrEmpty(meta.CategoryFull) ||
                !string.IsNullOrEmpty(meta.Genre))
                Assert.NotNull(meta.Tags);
            if (extra.TryGetValue("ixml.USER.MANUFACTURER", out string? manufacturer))
                Assert.Equal(manufacturer, meta.Manufacturer);
            if (extra.TryGetValue("USER.MICPERSPECTIVE", out string? micPersp))
                Assert.Equal(micPersp, meta.MicPerspective);
            if (extra.TryGetValue("USER.SUBCATEGORY", out string? subcat) || extra.TryGetValue("ASWG.subCategory", out subcat))
                Assert.Equal(subcat, meta.Subcategory);
            if (extra.TryGetValue("USER.RATING", out string? ratingRaw))
            {
                if (double.TryParse(ratingRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double ratingVal))
                    Assert.Equal((uint)Math.Round(ratingVal), meta.Rating);
            }

            // BWF bext 字段
            if (extra.TryGetValue("bext.coding_history", out string? codingHistory))
                Assert.Equal(codingHistory, meta.BwfCodingHistory);
            if (extra.TryGetValue("bext.originator", out string? originator))
                Assert.Equal(originator, meta.BwfOriginator);
            if (extra.TryGetValue("bext.originatorRef", out string? originatorRef))
                Assert.Equal(originatorRef, meta.BwfOriginatorRef);
        }
    }

    /// <summary>
    /// Boom 目录的 WAV 文件应包含嵌入的封面图片
    /// </summary>
    [Fact]
    public void ReadMetadata_ShouldContainArtwork_ForBoomFiles()
    {
        string[] wavFiles = GetWavFiles("Boom");
        if (wavFiles.Length == 0) return;

        AudioMetadataReader reader = new();

        foreach (string wavPath in wavFiles)
        {
            FileInfo file = new(wavPath);
            AudioFileMeta meta = reader.ReadMetadata(file);

            Assert.NotNull(meta.Artwork);
            Assert.NotEmpty(meta.Artwork);
        }
    }

    /// <summary>
    /// Sound Idea 目录的 WAV 文件元数据最少：仅基础技术参数，
    /// 无 iXML、BWF 或嵌入图片
    /// </summary>
    [Fact]
    public void ReadMetadata_ShouldHaveNoOptionalMetadata_ForSoundIdeaFiles()
    {
        string[] wavFiles = GetWavFiles("Sound Idea");
        if (wavFiles.Length == 0) return;

        AudioMetadataReader reader = new();

        foreach (string wavPath in wavFiles)
        {
            FileInfo file = new(wavPath);
            AudioFileMeta meta = reader.ReadMetadata(file);

            // 必备条目正确
            Assert.NotEqual(0.0, meta.Duration);
            Assert.True(meta.BitDepth > 0);
            Assert.True(meta.Channels > 0);
            Assert.True(meta.SampleRate > 0);
            Assert.Equal("WAV", meta.Type);
            Assert.Equal(wavPath, meta.Path);
            Assert.Equal(file.Name, meta.Filename);
            Assert.NotEmpty(meta.Fingerprint);

            // 可选字段为空或默认值（Sound Idea 无附加字段）
            Assert.Null(meta.Category);
            Assert.Null(meta.Subcategory);
            Assert.Null(meta.CatId);
            Assert.Null(meta.Library);
            Assert.Null(meta.FxName);
            Assert.Null(meta.Keywords);
            Assert.Null(meta.Tags);
            Assert.Null(meta.BwfCodingHistory);
            Assert.Null(meta.BwfOriginator);
            Assert.Null(meta.BwfOriginatorRef);
            Assert.Null(meta.Artwork);
        }
    }
}
