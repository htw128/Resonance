using ATL;

namespace OCES.Resonance.AtlFieldExtractor;

class DumpCodingHistory
{
    // static void Main(string[] args)
    // {
    //     string sourceDir = args.Length > 0
    //         ? args[0]
    //         : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../data/source"));
    //
    //     Console.WriteLine($"扫描目录: {sourceDir}");
    //
    //     if (!Directory.Exists(sourceDir))
    //     {
    //         Console.WriteLine($"目录不存在: {sourceDir}");
    //         return;
    //     }
    //
    //     var wavFiles = Directory.GetFiles(sourceDir, "*.wav", SearchOption.AllDirectories);
    //     Console.WriteLine($"找到 {wavFiles.Length} 个 WAV 文件");
    //
    //     foreach (var wavFile in wavFiles)
    //     {
    //         try
    //         {
    //             DumpFile(wavFile);
    //         }
    //         catch (Exception ex)
    //         {
    //             Console.WriteLine($"处理文件失败: {wavFile}");
    //             Console.WriteLine($"错误: {ex.Message}");
    //         }
    //     }
    //
    //     Console.WriteLine("处理完成！");
    // }

    static void DumpFile(string wavFilePath)
    {
        Console.WriteLine($"处理: {wavFilePath}");

        Track track = new(wavFilePath);

        if (track.AdditionalFields == null ||
            !track.AdditionalFields.TryGetValue("bext.codingHistory", out string? codingHistory))
        {
            Console.WriteLine("  -> 无 bext.codingHistory 字段");
            return;
        }

        Console.WriteLine($"  -> 字符串长度: {codingHistory.Length}");

        // 用 Latin-1 编码转回字节（Latin-1 把 Unicode 0x00-0xFF 直接映射为 byte 0x00-0xFF）
        byte[] bytes = System.Text.Encoding.Latin1.GetBytes(codingHistory);
        string outputPath = Path.Combine(
            Path.GetDirectoryName(wavFilePath)!,
            Path.GetFileNameWithoutExtension(wavFilePath) + ".codingHistory.bin"
        );

        File.WriteAllBytes(outputPath, bytes);
        Console.WriteLine($"  -> 已保存: {outputPath}");
        Console.WriteLine($"  -> 字节数: {bytes.Length}");

        // 打印前 64 个字节的 hex
        int hexPreview = Math.Min(64, bytes.Length);
        Console.Write("  -> Hex 前 64 字节: ");
        for (int i = 0; i < hexPreview; i++)
        {
            Console.Write($"{bytes[i]:X2} ");
            if ((i + 1) % 16 == 0) Console.Write(" ");
        }
        Console.WriteLine();

        // 打印前 64 个字节的 ASCII（不可打印字符用 . 替代）
        Console.Write("  -> ASCII 前 64 字节: ");
        for (int i = 0; i < hexPreview; i++)
        {
            char c = (char)bytes[i];
            Console.Write(c >= 32 && c < 127 ? c : '.');
            if ((i + 1) % 16 == 0) Console.Write(" ");
        }
        Console.WriteLine();
    }
}
