using OCES.Resonance.Core;

namespace Core.Tests;

public class IntegratedTest
{
    static readonly string _dataSourceRoot = "/Volumes/Library/Boom Library/Boom Library - Alien Life/Alien_Life_DS";

    static string GetWavDir(string vendor)
    {
        string dir = Path.Combine(_dataSourceRoot, vendor);
        return Directory.Exists(dir) ? dir : string.Empty;
    }

    static string NewDbName() => $"integrated_{Guid.NewGuid():N}";
    static string DbPath(string dbName) =>
        $"{Path.Combine(PreferencesManager.GetDefaultDatabasePath(), dbName)}.rdb";

    [Fact]
    public void ScanReadWritePipeline_ShouldGenerateDatabase()
    {
        string sourceDir = _dataSourceRoot;
        if (string.IsNullOrEmpty(sourceDir))
        {
            return;
        }

        AudioFileScanner scanner = new();
        AudioMetadataReader reader = new();
        string[] wavFiles = scanner.ScanDirectory(sourceDir, recursive: true)
            .Where(f => f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (wavFiles.Length == 0)
        {
            return;
        }

        List<AudioFileMeta> metaList = wavFiles.Select(f => reader.ReadMetadata(new FileInfo(f))).ToList();

        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        int insertedCount = Database.AddEntries(metaList, dbName);

        try
        {
            Assert.Equal(wavFiles.Length, insertedCount);

            foreach (AudioFileMeta meta in metaList)
            {
                AudioFileMeta? retrieved = Database.GetEntryByUniqueId(meta.UniqueId, dbName);
                Assert.NotNull(retrieved);

                Assert.Equal(meta.Fingerprint, retrieved!.Fingerprint);
                Assert.Equal(meta.Path, retrieved.Path);
                Assert.Equal(meta.Filename, retrieved.Filename);
                Assert.Equal(meta.Duration, retrieved.Duration);
                Assert.Equal(meta.BitDepth, retrieved.BitDepth);
                Assert.Equal(meta.Channels, retrieved.Channels);
                Assert.Equal(meta.SampleRate, retrieved.SampleRate);
                Assert.Equal(meta.Type, retrieved.Type);

                if (meta.Artwork != null)
                {
                    Assert.NotNull(retrieved.ArtworkFingerprint);
                    byte[]? artworkData = Database.GetArtworkData(retrieved.ArtworkFingerprint!, dbName);
                    Assert.NotNull(artworkData);
                }
            }
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }
}
