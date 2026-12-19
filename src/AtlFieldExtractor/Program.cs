using ATL;

namespace OCES.Resonance.AtlFieldExtractor;

class Program
{
    static void Main(string[] args)
    {
        // 默认扫描路径：项目的 data/source 目录
        string sourceDir = args.Length > 0 
            ? args[0] 
            : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../data/source"));
    
        Console.WriteLine($"扫描目录: {sourceDir}");
    
        if (!Directory.Exists(sourceDir))
        {
            Console.WriteLine($"目录不存在: {sourceDir}");
            return;
        }
    
        // 查找所有 WAV 文件
        string[] wavFiles = Directory.GetFiles(sourceDir, "*.wav", SearchOption.AllDirectories);
    
        Console.WriteLine($"找到 {wavFiles.Length} 个 WAV 文件");
    
        foreach (string wavFile in wavFiles)
        {
            try
            {
                ProcessFile(wavFile);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理文件失败: {wavFile}");
                Console.WriteLine($"错误: {ex.Message}");
            }
        }
    
        Console.WriteLine("处理完成！");
    }

    static void ProcessFile(string wavFilePath)
    {
        Console.WriteLine($"处理: {wavFilePath}");

        Track track = new(wavFilePath);
        string outputPath = Path.ChangeExtension(wavFilePath, ".atl.txt");

        using StreamWriter writer = new(outputPath);
        writer.WriteLine("=== ATL Track 基础属性 ===");
        writer.WriteLine();

        // 基础技术信息
        writer.WriteLine($"DurationMs: {track.DurationMs}");
        writer.WriteLine($"Duration: {track.Duration}");
        writer.WriteLine($"SampleRate: {track.SampleRate}");
        writer.WriteLine($"BitDepth: {track.BitDepth}");
        writer.WriteLine($"Channels: {track.ChannelsArrangement.NbChannels}");
        writer.WriteLine($"ChannelsArrangement: {track.ChannelsArrangement}");

        writer.WriteLine();
        writer.WriteLine("=== ATL 元数据字段 ===");
        writer.WriteLine();

        // 通用元数据
        writer.WriteLine($"Title: {track.Title}");
        writer.WriteLine($"Artist: {track.Artist}");
        writer.WriteLine($"Album: {track.Album}");
        writer.WriteLine($"AlbumArtist: {track.AlbumArtist}");
        writer.WriteLine($"Composer: {track.Composer}");
        writer.WriteLine($"Comment: {track.Comment}");
        writer.WriteLine($"Genre: {track.Genre}");
        writer.WriteLine($"Year: {track.Year}");
        writer.WriteLine($"TrackNumber: {track.TrackNumber}");
        writer.WriteLine($"DiscNumber: {track.DiscNumber}");
        writer.WriteLine($"Publisher: {track.Publisher}");
        writer.WriteLine($"Copyright: {track.Copyright}");
        writer.WriteLine($"Description: {track.Description}");
        writer.WriteLine($"OriginalReleaseDate: {track.OriginalReleaseDate}");
        writer.WriteLine($"Date: {track.Date}");
        writer.WriteLine($"BPM: {track.BPM}");
        writer.WriteLine($"Group: {track.Group}");
        writer.WriteLine($"SeriesTitle: {track.SeriesTitle}");
        writer.WriteLine($"SeriesPart: {track.SeriesPart}");

        writer.WriteLine();
        writer.WriteLine("=== ATL AdditionalFields (额外字段) ===");
        writer.WriteLine();

        // 打印所有附加字段
        if (track.AdditionalFields != null && track.AdditionalFields.Count > 0)
        {
            foreach (KeyValuePair<string, string> field in track.AdditionalFields.OrderBy(f => f.Key))
            {
                writer.WriteLine($"[{field.Key}] = {field.Value}");
            }
        }
        else
        {
            writer.WriteLine("(无附加字段)");
        }

        writer.WriteLine();
        writer.WriteLine("=== ATL AdditionalImages (封面/图片) ===");
        writer.WriteLine();

        // 打印图片信息
        if (track.EmbeddedPictures != null && track.EmbeddedPictures.Count > 0)
        {
            foreach (PictureInfo? pic in track.EmbeddedPictures)
            {
                writer.WriteLine($"PictureType: {pic.PicType}");
                writer.WriteLine($"Description: {pic.Description}");
                writer.WriteLine($"MimeType: {pic.MimeType}");
                writer.WriteLine($"Data Length: {pic.PictureData?.Length ?? 0} bytes");
                writer.WriteLine();
            }
        }
        else
        {
            writer.WriteLine("(无嵌入图片)");
        }

        writer.WriteLine();
        writer.WriteLine("=== ATL Chapters (章节信息) ===");
        writer.WriteLine();

        // 打印章节信息
        if (track.Chapters != null && track.Chapters.Count > 0)
        {
            foreach (ChapterInfo? chapter in track.Chapters)
            {
                writer.WriteLine($"Title: {chapter.Title}");
                writer.WriteLine($"StartTime: {chapter.StartTime}");
                writer.WriteLine($"EndTime: {chapter.EndTime}");
                writer.WriteLine($"Sub-Title: {chapter.Subtitle}");
                writer.WriteLine();
            }
        }
        else
        {
            writer.WriteLine("(无章节信息)");
        }

        Console.WriteLine($"  -> 已保存: {outputPath}");
    }
}
