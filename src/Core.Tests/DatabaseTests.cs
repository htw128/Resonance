using System.Data.SQLite;
using Dapper;
using OCES.Resonance.Core;

namespace Core.Tests;

public class DatabaseTests
{
    static string NewDbName() => $"test_{Guid.NewGuid():N}";

    [Fact]
    public void InitializeDatabase_ShouldCreateAudioFilesTable()
    {
        string dbName = NewDbName();
        string dbPath = $"{Path.Combine(PreferencesManager.GetDefaultDatabasePath(), dbName)}.rdb";

        try
        {
            // Act
            Database.InitializeDatabase(dbName);

            // Assert — 用自己的 SQLite 连接验证
            using SQLiteConnection conn = new($"Data Source={dbPath};Version=3;");
            conn.Open();

            // 1. 表存在
            int tableCount = conn.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='audio_files';");
            Assert.Equal(1, tableCount);

            // 2. 核心列存在（抽查）
            HashSet<string> columns = conn.Query<string>(
                "SELECT name FROM pragma_table_info('audio_files') ORDER BY cid;").ToHashSet();
            Assert.Contains("id", columns);
            Assert.Contains("unique_id", columns);
            Assert.Contains("fingerprint", columns);
            Assert.Contains("path", columns);
            Assert.Contains("filename", columns);
            Assert.Contains("duration", columns);
            Assert.Contains("bpm", columns);
            Assert.Contains("description", columns);

            Assert.Contains("artwork_fingerprint", columns);
            Assert.DoesNotContain("artwork", columns); // 旧 BLOB 列不应存在

            // 3. 索引存在
            HashSet<string> indexes = conn.Query<string>(
                "SELECT name FROM sqlite_master WHERE type='index' AND tbl_name='audio_files';")
                .ToHashSet();
            Assert.Contains("idx_file_name", indexes);
            Assert.Contains("idx_fingerprint", indexes);
            Assert.Contains("idx_path", indexes);
            Assert.Contains("idx_unique_id", indexes);
            Assert.Contains("idx_description", indexes);
            Assert.Contains("idx_artwork_fingerprint", indexes);

            // 4. artworks 表存在
            int artworksTableCount = conn.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='artworks';");
            Assert.Equal(1, artworksTableCount);

            HashSet<string> artworksColumns = conn.Query<string>(
                "SELECT name FROM pragma_table_info('artworks') ORDER BY cid;").ToHashSet();
            Assert.Contains("fingerprint", artworksColumns);
            Assert.Contains("data", artworksColumns);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void InitializeDatabase_ShouldBeIdempotent()
    {
        string dbName = NewDbName();
        string dbPath = $"{Path.Combine(PreferencesManager.GetDefaultDatabasePath(), dbName)}.rdb";

        try
        {
            // Act — 连续调用两次
            Database.InitializeDatabase(dbName);
            Exception? exception = Record.Exception(() => Database.InitializeDatabase(dbName));

            // Assert — 不应抛出异常
            Assert.Null(exception);

            // 表仍然只有一个
            using SQLiteConnection conn = new($"Data Source={dbPath};Version=3;");
            conn.Open();
            int tableCount = conn.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='audio_files';");
            Assert.Equal(1, tableCount);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }
    
    #region 读取方法测试

    static string DbPath(string dbName) =>
        $"{Path.Combine(PreferencesManager.GetDefaultDatabasePath(), dbName)}.rdb";

    static AudioFileMeta CreateSampleMeta(int id = 0)
    {
        string guid = Guid.NewGuid().ToString("N");
        return new AudioFileMeta
        {
            Id = id,
            UniqueId = guid,
            ShortId = "TEST",
            Fingerprint = guid + guid,
            Path = $"/test/path/{guid}.wav",
            Filename = $"{guid}.wav",
            Folder = "test",
            Directory = "/test/path",
            Duration = 2.5,
            BitDepth = 24,
            Channels = 2,
            SampleRate = 48000,
            Type = "WAV",
            DateAdded = DateTime.UtcNow,
            LastWriteTime = DateTime.UtcNow,
            CreationTime = DateTime.UtcNow,
            Description = "Test explosion sound",
            Category = "SFX",
            Keywords = "test,boom,explosion",
            Tags = "SFX,test",
            FxName = "Test Explosion Boom",
        };
    }

    [Fact]
    public void AddEntry_Then_GetEntryById_ShouldReturnRecord()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta meta = CreateSampleMeta();
        Assert.True(Database.AddEntry(meta, dbName));

        try
        {
            AudioFileMeta? retrieved = Database.GetEntryById(meta.Id, dbName);
            Assert.NotNull(retrieved);
            Assert.Equal(meta.UniqueId, retrieved!.UniqueId);
            Assert.Equal(meta.Filename, retrieved.Filename);
            Assert.Equal(meta.Duration, retrieved.Duration);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void GetEntryById_NotFound_ShouldReturnNull()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);

        try
        {
            AudioFileMeta? result = Database.GetEntryById(int.MaxValue, dbName);
            Assert.Null(result);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void AddEntry_Then_GetEntryByUniqueId_ShouldReturnRecord()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta meta = CreateSampleMeta();
        Database.AddEntry(meta, dbName);

        try
        {
            AudioFileMeta? retrieved = Database.GetEntryByUniqueId(meta.UniqueId, dbName);
            Assert.NotNull(retrieved);
            Assert.Equal(meta.Fingerprint, retrieved!.Fingerprint);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void GetEntryByUniqueId_NotFound_ShouldReturnNull()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);

        try
        {
            AudioFileMeta? result = Database.GetEntryByUniqueId("nonexistent-guid", dbName);
            Assert.Null(result);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void QueryEntries_ShouldFilterBySearchText()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta meta = CreateSampleMeta();
        meta.Description = "Unique underwater ambience loop";
        meta.Tags = "water,ocean,deep";
        Database.AddEntry(meta, dbName);

        try
        {
            List<AudioFileMeta> results = Database.QueryEntries(searchText: "underwater", databaseName: dbName).ToList();
            Assert.Single(results);
            Assert.Equal(meta.UniqueId, results[0].UniqueId);

            List<AudioFileMeta> empty = Database.QueryEntries(searchText: "zzz_nonexistent_zzz", databaseName: dbName).ToList();
            Assert.Empty(empty);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void QueryEntries_ShouldFilterByDuration()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta shortMeta = CreateSampleMeta();
        shortMeta.Duration = 1.0;
        AudioFileMeta longMeta = CreateSampleMeta();
        longMeta.Duration = 10.0;

        Database.AddEntries([shortMeta, longMeta], dbName);

        try
        {
            List<AudioFileMeta> results = Database.QueryEntries(minDuration: 5.0, databaseName: dbName).ToList();
            Assert.Single(results);
            Assert.Equal(longMeta.UniqueId, results[0].UniqueId);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void QueryEntries_ShouldSupportPagination()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        List<AudioFileMeta> entries = Enumerable.Range(0, 5).Select(_ => CreateSampleMeta()).ToList();
        Database.AddEntries(entries, dbName);

        try
        {
            List<AudioFileMeta> page = Database.QueryEntries(limit: 2, offset: 1, databaseName: dbName).ToList();
            Assert.Equal(2, page.Count);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void SearchEntries_ShouldFindByKeyword()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta meta = CreateSampleMeta();
        meta.Tags = "magic,spell,fireball";
        Database.AddEntry(meta, dbName);

        try
        {
            List<AudioFileMeta> results = Database.SearchEntries("fireball", databaseName: dbName).ToList();
            Assert.Single(results);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void GetTotalCount_ShouldRespectSearchFilter()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta meta = CreateSampleMeta();
        string uniqueTag = $"UNIQUE_TAG_{meta.UniqueId[..8]}";
        meta.Description = uniqueTag;
        Database.AddEntry(meta, dbName);

        try
        {
            int count = Database.GetTotalCount(searchText: uniqueTag, databaseName: dbName);
            Assert.Equal(1, count);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void AddEntries_ShouldReturnCorrectCount()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        List<AudioFileMeta> entries = Enumerable.Range(0, 3).Select(_ => CreateSampleMeta()).ToList();

        try
        {
            int count = Database.AddEntries(entries, dbName);
            Assert.Equal(3, count);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    #endregion

    #region Artwork 测试

    [Fact]
    public void AddEntry_WithArtwork_ShouldStoreFingerprintAndRetrieveData()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        AudioFileMeta meta = CreateSampleMeta();
        byte[] artworkData = [0x89, 0x50, 0x4E, 0x47];
        meta.Artwork = artworkData;

        Assert.True(Database.AddEntry(meta, dbName));

        try
        {
            AudioFileMeta? retrieved = Database.GetEntryById(meta.Id, dbName);
            Assert.NotNull(retrieved);
            Assert.NotNull(retrieved!.ArtworkFingerprint);
            Assert.Equal(64, retrieved.ArtworkFingerprint!.Length);

            byte[]? actualData = Database.GetArtworkData(retrieved.ArtworkFingerprint, dbName);
            Assert.NotNull(actualData);
            Assert.Equal(artworkData, actualData);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void AddEntries_WithDuplicateArtwork_ShouldDeduplicate()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        byte[] artworkData = [0xFF, 0xD8, 0xFF, 0xE0];

        AudioFileMeta meta1 = CreateSampleMeta();
        meta1.Artwork = artworkData;
        AudioFileMeta meta2 = CreateSampleMeta();
        meta2.Artwork = artworkData;

        Database.AddEntries([meta1, meta2], dbName);

        try
        {
            Assert.NotNull(meta1.ArtworkFingerprint);
            Assert.Equal(meta1.ArtworkFingerprint, meta2.ArtworkFingerprint);

            using SQLiteConnection conn = new($"Data Source={dbPath};Version=3;");
            conn.Open();
            int artworkCount = conn.ExecuteScalar<int>("SELECT COUNT(*) FROM artworks;");
            Assert.Equal(1, artworkCount);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void DeleteOrphanedArtworks_ShouldRemoveUnreferencedRecords()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);
        byte[] artworkData = [0x47, 0x49, 0x46, 0x38];

        AudioFileMeta meta = CreateSampleMeta();
        meta.Artwork = artworkData;
        Database.AddEntry(meta, dbName);

        try
        {
            string fingerprint = meta.ArtworkFingerprint!;
            Assert.NotNull(Database.GetArtworkData(fingerprint, dbName));

            using SQLiteConnection conn = new($"Data Source={dbPath};Version=3;");
            conn.Open();
            conn.Execute("DELETE FROM audio_files WHERE unique_id = @UniqueId", new { meta.UniqueId });

            int deleted = Database.DeleteOrphanedArtworks(dbName);
            Assert.Equal(1, deleted);

            Assert.Null(Database.GetArtworkData(fingerprint, dbName));
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    [Fact]
    public void GetArtworkData_NonExistent_ShouldReturnNull()
    {
        string dbName = NewDbName();
        string dbPath = DbPath(dbName);
        Database.InitializeDatabase(dbName);

        try
        {
            byte[]? result = Database.GetArtworkData("nonexistentfingerprint000000000000000000000000000000000000000000000000", dbName);
            Assert.Null(result);
        }
        finally
        {
            if (File.Exists(dbPath)) File.Delete(dbPath);
        }
    }

    #endregion
}
