using System.Data;
using System.Data.SQLite;
using Blake3;
using Dapper;

namespace OCES.Resonance.Core;

public static class Database
{
    static Database()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }
    /// <summary>
    /// 获取数据库连接
    /// </summary>
    /// <param name="dbName">数据库名称（不含扩展名）</param>
    /// <returns>数据库连接</returns>
    internal static IDbConnection GetConnection(string dbName = "default")
    {
        string connectionString = $"Data Source={Path.Combine(PreferencesManager.GetDefaultDatabasePath(), dbName)}.rdb;Version=3;";
        return new SQLiteConnection(connectionString);
    }
    
    /// <summary>
    /// 初始化数据库表结构
    /// </summary>
    public static void InitializeDatabase(string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        
        const string sql = """

                           CREATE TABLE IF NOT EXISTS audio_files (
                               id INTEGER PRIMARY KEY AUTOINCREMENT,
                               unique_id TEXT NOT NULL UNIQUE,
                               short_id TEXT,
                               fingerprint TEXT NOT NULL,
                               path TEXT NOT NULL,
                               filename TEXT NOT NULL,
                               folder TEXT NOT NULL,
                               directory TEXT NOT NULL,
                               duration REAL NOT NULL,
                               total_samples REAL NOT NULL,
                               bit_depth INTEGER NOT NULL,
                               channels INTEGER NOT NULL,
                               sample_rate REAL NOT NULL,
                               type TEXT NOT NULL,
                               date_added TEXT NOT NULL,
                               original_modification_date TEXT NOT NULL,
                               origination_time TEXT NOT NULL,
                               
                               bpm REAL,
                               frame_rate TEXT,
                               timecode INTEGER,
                               description TEXT,
                               category TEXT,
                               subcategory TEXT,
                               cat_id TEXT,
                               category_full TEXT,
                               genre TEXT,
                               style TEXT,
                               mood TEXT,
                               keywords TEXT,
                               tags TEXT,
                               rating INTEGER,
                               artist TEXT,
                               composer TEXT,
                               designer TEXT,
                               recordist TEXT,
                               publisher TEXT,
                               manufacturer TEXT,
                               originator TEXT,
                               originator_ref TEXT,
                               project_name TEXT,
                               library TEXT,
                               cd_title TEXT,
                               track_title TEXT,
                               episode TEXT,
                               scene TEXT,
                               take TEXT,
                               tape TEXT,
                               cue_number INTEGER,
                               sync_point INTEGER,
                               release_date TEXT,
                               track_year INTEGER,
                               is_edited INTEGER,
                               is_split INTEGER,
                               location TEXT,
                               [group] TEXT,
                               markers TEXT,
                               comments TEXT,
                               notes TEXT,
                               copyright TEXT,
                               coding_history TEXT,
                               microphone TEXT,
                               mic_perspective TEXT,
                               user1 TEXT,
                               user2 TEXT,
                               user3 TEXT,
                               user4 TEXT,
                               user5 TEXT,
                               user6 TEXT,
                               user7 TEXT,
                               user8 TEXT,
                               fx_name TEXT,
                               channel_layout TEXT,
                               bwf_umid BLOB,
                               disk_number INTEGER,
                                track_number INTEGER,
                                artwork_fingerprint TEXT,
                                waveform BLOB
                            );

                            CREATE INDEX if not exists idx_file_name on audio_files(filename);
                            CREATE INDEX if not exists idx_fingerprint on audio_files(fingerprint);
                            CREATE INDEX if not exists idx_path on audio_files(path);
                            CREATE INDEX if not exists idx_unique_id on audio_files(unique_id);
                             CREATE INDEX if not exists idx_description on audio_files(description);
                             CREATE INDEX if not exists idx_tags on audio_files(tags);
                             CREATE INDEX if not exists idx_artwork_fingerprint on audio_files(artwork_fingerprint);

                            CREATE TABLE IF NOT EXISTS artworks (
                                fingerprint TEXT PRIMARY KEY,
                                data BLOB NOT NULL
                            );
                                   
                           """;
        
        connection.Execute(sql);
    }
    
    /// <summary>
    /// 添加单条音频记录
    /// </summary>
    /// <param name="meta">音频元数据</param>
    /// <returns>是否添加成功</returns>
    public static bool AddEntry(AudioFileMeta meta, string databaseName = "default")
    {
        try
        {
            using IDbConnection connection = GetConnection(databaseName);
            connection.Open();
            
            const string sql = @"
                INSERT INTO audio_files (
                    unique_id, short_id, fingerprint, path, filename, folder, directory,
                    duration, total_samples, bit_depth, channels, sample_rate, type,
                    date_added, original_modification_date, origination_time,
                    bpm, frame_rate, timecode, description, category, subcategory,
                    cat_id, category_full, genre, style, mood, keywords, tags, rating,
                    artist, composer, designer, recordist, publisher, manufacturer,
                    originator, originator_ref, project_name, library, cd_title,
                    track_title, episode, scene, take, tape, cue_number, sync_point,
                    release_date, track_year, is_edited, is_split, location, [group],
                    markers, comments, notes, copyright, coding_history, microphone,
                    mic_perspective,
                    fx_name, channel_layout, bwf_umid, disk_number, track_number, artwork_fingerprint, waveform,
                    user1, user2, user3, user4, user5, user6, user7, user8
                ) VALUES (
                    @UniqueId, @ShortId, @Fingerprint, @Path, @Filename, @Folder, @Directory,
                    @Duration, 0, @BitDepth, @Channels, @SampleRate, @Type,
                    @DateAdded, @LastWriteTime, @CreationTime,
                    @Bpm, @FrameRate, @Timecode, @Description, @Category, @Subcategory,
                    @CatId, @CategoryFull, @Genre, @Style, @Mood, @Keywords, @Tags, @Rating,
                    @Artist, @Composer, @Designer, @Recordist, @Publisher, @Manufacturer,
                    @BwfOriginator, @BwfOriginatorRef, @ProjectName, @Library, @CdTitle,
                    @TrackTitle, @Episode, @Scene, @Take, @Tape, @CueNumber, @SyncPoint,
                    @ReleaseDate, @TrackYear, @IsEdited, @IsSplit, @Location, @Group,
                    @Markers, @Comments, @Notes, @Copyright, @BwfCodingHistory, @Microphone,
                    @MicPerspective,
                    @FxName, @ChannelLayout, @BwfUmid, @DiskNumber, @TrackNumber, @ArtworkFingerprint, @Waveform,
                    @User1, @User2, @User3, @User4, @User5, @User6, @User7, @User8
                );
            ";
            
            if (meta.Artwork is { Length: > 0 })
            {
                meta.ArtworkFingerprint = ComputeArtworkFingerprint(meta.Artwork);
                EnsureArtwork(connection, null, meta.ArtworkFingerprint, meta.Artwork);
            }
            
            int newId = connection.ExecuteScalar<int>(sql + "; SELECT last_insert_rowid();", meta);
            meta.Id = newId;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    
    /// <summary>
    /// 批量添加音频记录
    /// </summary>
    /// <param name="entries">音频元数据列表</param>
    /// <returns>成功添加的记录数</returns>
    public static int AddEntries(IEnumerable<AudioFileMeta> entries, string databaseName = "default")
    {
        int count = 0;
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        
        using IDbTransaction transaction = connection.BeginTransaction();
        try
        {
            const string sql = @"
                INSERT INTO audio_files (
                    unique_id, short_id, fingerprint, path, filename, folder, directory,
                    duration, total_samples, bit_depth, channels, sample_rate, type,
                    date_added, original_modification_date, origination_time,
                    bpm, frame_rate, timecode, description, category, subcategory,
                    cat_id, category_full, genre, style, mood, keywords, tags, rating,
                    artist, composer, designer, recordist, publisher, manufacturer,
                    originator, originator_ref, project_name, library, cd_title,
                    track_title, episode, scene, take, tape, cue_number, sync_point,
                    release_date, track_year, is_edited, is_split, location, [group],
                    markers, comments, notes, copyright, coding_history, microphone,
                    mic_perspective,
                    fx_name, channel_layout, bwf_umid, disk_number, track_number, artwork_fingerprint, waveform,
                    user1, user2, user3, user4, user5, user6, user7, user8
                ) VALUES (
                    @UniqueId, @ShortId, @Fingerprint, @Path, @Filename, @Folder, @Directory,
                    @Duration, 0, @BitDepth, @Channels, @SampleRate, @Type,
                    @DateAdded, @LastWriteTime, @CreationTime,
                    @Bpm, @FrameRate, @Timecode, @Description, @Category, @Subcategory,
                    @CatId, @CategoryFull, @Genre, @Style, @Mood, @Keywords, @Tags, @Rating,
                    @Artist, @Composer, @Designer, @Recordist, @Publisher, @Manufacturer,
                    @BwfOriginator, @BwfOriginatorRef, @ProjectName, @Library, @CdTitle,
                    @TrackTitle, @Episode, @Scene, @Take, @Tape, @CueNumber, @SyncPoint,
                    @ReleaseDate, @TrackYear, @IsEdited, @IsSplit, @Location, @Group,
                    @Markers, @Comments, @Notes, @Copyright, @BwfCodingHistory, @Microphone,
                    @MicPerspective,
                    @FxName, @ChannelLayout, @BwfUmid, @DiskNumber, @TrackNumber, @ArtworkFingerprint, @Waveform,
                    @User1, @User2, @User3, @User4, @User5, @User6, @User7, @User8
                );
            ";
            
            foreach (AudioFileMeta entry in entries)
            {
                if (entry.Artwork is { Length: > 0 })
                {
                    entry.ArtworkFingerprint = ComputeArtworkFingerprint(entry.Artwork);
                    EnsureArtwork(connection, transaction, entry.ArtworkFingerprint, entry.Artwork);
                }
                connection.Execute(sql, entry, transaction);
                count++;
            }
            
            transaction.Commit();
        }
        catch (Exception)
        {
            transaction.Rollback();
            throw;
        }
        
        return count;
    }
    
    /// <summary>
    /// 检查记录是否已存在
    /// </summary>
    /// <param name="fingerprint">文件 BLAKE3 指纹</param>
    /// <param name="filePath">文件路径</param>
    /// <returns>是否存在</returns>
    public static bool EntryExists(string fingerprint, string filePath, string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        
        const string sql = @"
            SELECT COUNT(*) FROM audio_files 
            WHERE fingerprint = @Fingerprint OR path = @Path;
        ";
        
        int count = connection.ExecuteScalar<int>(sql, new { Fingerprint = fingerprint, Path = filePath });
        return count > 0;
    }

    #region 读取

    // 详情查询公共列（含 BLOB），用于 GetEntryById / GetEntryByUniqueId
    const string DetailSelectColumns = @"
        id, unique_id, short_id, fingerprint, path, filename, folder, directory,
        duration, bit_depth, channels, sample_rate, type,
        date_added, original_modification_date AS last_write_time, origination_time AS creation_time,
        bpm, frame_rate, timecode, description, category, subcategory,
        cat_id, category_full, genre, style, mood, keywords, tags, rating,
        artist, composer, designer, recordist, publisher, manufacturer,
        originator AS bwf_originator, originator_ref AS bwf_originator_ref, project_name, library, cd_title,
        track_title, episode, scene, take, tape, cue_number, sync_point,
        release_date, track_year, is_edited, is_split, location, [group],
        markers, comments, notes, copyright, coding_history AS bwf_coding_history, microphone,
        mic_perspective,
        fx_name, channel_layout, disk_number, track_number,
        artwork_fingerprint, waveform, bwf_umid,
        user1, user2, user3, user4, user5, user6, user7, user8";

    // 列表查询公共列（排除 BLOB：waveform / bwf_umid），减少数据传输
    const string ListSelectColumns = @"
        id, unique_id, short_id, fingerprint, path, filename, folder, directory,
        duration, bit_depth, channels, sample_rate, type,
        date_added, original_modification_date AS last_write_time, origination_time AS creation_time,
        bpm, frame_rate, timecode, description, category, subcategory,
        cat_id, category_full, genre, style, mood, keywords, tags, rating,
        artist, composer, designer, recordist, publisher, manufacturer,
        originator AS bwf_originator, originator_ref AS bwf_originator_ref, project_name, library, cd_title,
        track_title, episode, scene, take, tape, cue_number, sync_point,
        release_date, track_year, is_edited, is_split, location, [group],
        markers, comments, notes, copyright, coding_history AS bwf_coding_history, microphone,
        mic_perspective,
        fx_name, channel_layout, disk_number, track_number,
        artwork_fingerprint,
        user1, user2, user3, user4, user5, user6, user7, user8";

    // 排序白名单，防止 SQL 注入
    static readonly HashSet<string> AllowedSortColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "filename", "duration", "sample_rate", "channels",
        "date_added", "rating", "type", "category", "id",
    };

    /// <summary>
    /// 按主键取回单条记录（含 BLOB 字段：artwork / waveform / bwf_umid）
    /// </summary>
    public static AudioFileMeta? GetEntryById(int id, string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();

        const string sql = $"SELECT {DetailSelectColumns} FROM audio_files WHERE id = @Id;";

        return connection.QueryFirstOrDefault<AudioFileMeta>(sql, new { Id = id });
    }

    /// <summary>
    /// 按全局唯一标识符取回单条记录（含 BLOB 字段）
    /// </summary>
    public static AudioFileMeta? GetEntryByUniqueId(string uniqueId, string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();

        const string sql = $"SELECT {DetailSelectColumns} FROM audio_files WHERE unique_id = @UniqueId;";

        return connection.QueryFirstOrDefault<AudioFileMeta>(sql, new { UniqueId = uniqueId });
    }

    /// <summary>
    /// 多条件过滤查询（排除 BLOB 字段），支持分页和排序
    /// </summary>
    public static IEnumerable<AudioFileMeta> QueryEntries(
        string? searchText = null,
        double? minDuration = null,
        double? maxDuration = null,
        int? sampleRate = null,
        int? channels = null,
        string? category = null,
        string? sortBy = null,
        bool sortDescending = false,
        int limit = 100,
        int offset = 0,
        string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();

        List<string> where = new();
        DynamicParameters parameters = new();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            where.Add("(filename LIKE @SearchText OR description LIKE @SearchText OR tags LIKE @SearchText OR fx_name LIKE @SearchText)");
            parameters.Add("@SearchText", $"%{searchText}%");
        }
        if (minDuration.HasValue)
        {
            where.Add("duration >= @MinDuration");
            parameters.Add("@MinDuration", minDuration.Value);
        }
        if (maxDuration.HasValue)
        {
            where.Add("duration <= @MaxDuration");
            parameters.Add("@MaxDuration", maxDuration.Value);
        }
        if (sampleRate.HasValue)
        {
            where.Add("sample_rate = @SampleRate");
            parameters.Add("@SampleRate", sampleRate.Value);
        }
        if (channels.HasValue)
        {
            where.Add("channels = @Channels");
            parameters.Add("@Channels", channels.Value);
        }
        if (!string.IsNullOrWhiteSpace(category))
        {
            where.Add("category = @Category");
            parameters.Add("@Category", category);
        }

        string whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";

        string orderBy = "ORDER BY date_added DESC";
        if (!string.IsNullOrWhiteSpace(sortBy) && AllowedSortColumns.Contains(sortBy))
        {
            string dir = sortDescending ? "DESC" : "ASC";
            orderBy = $"ORDER BY [{sortBy}] {dir}";
        }

        string sql = $"""
                          SELECT {ListSelectColumns}
                          FROM audio_files
                          {whereClause}
                          {orderBy}
                          LIMIT @Limit OFFSET @Offset;
                      """;

        parameters.Add("@Limit", limit);
        parameters.Add("@Offset", offset);

        return connection.Query<AudioFileMeta>(sql, parameters);
    }

    /// <summary>
    /// 文本搜索（filename / description / tags / fx_name），排除 BLOB 字段
    /// </summary>
    public static IEnumerable<AudioFileMeta> SearchEntries(string query, int limit = 100, int offset = 0, string databaseName = "default")
    {
        return QueryEntries(searchText: query, limit: limit, offset: offset, databaseName: databaseName);
    }

    /// <summary>
    /// 返回匹配条件的总记录数（用于分页控件）
    /// </summary>
    public static int GetTotalCount(
        string? searchText = null,
        double? minDuration = null,
        double? maxDuration = null,
        int? sampleRate = null,
        int? channels = null,
        string? category = null,
        string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();

        List<string> where = new();
        DynamicParameters parameters = new();

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            where.Add("(filename LIKE @SearchText OR description LIKE @SearchText OR tags LIKE @SearchText OR fx_name LIKE @SearchText)");
            parameters.Add("@SearchText", $"%{searchText}%");
        }
        if (minDuration.HasValue)
        {
            where.Add("duration >= @MinDuration");
            parameters.Add("@MinDuration", minDuration.Value);
        }
        if (maxDuration.HasValue)
        {
            where.Add("duration <= @MaxDuration");
            parameters.Add("@MaxDuration", maxDuration.Value);
        }
        if (sampleRate.HasValue)
        {
            where.Add("sample_rate = @SampleRate");
            parameters.Add("@SampleRate", sampleRate.Value);
        }
        if (channels.HasValue)
        {
            where.Add("channels = @Channels");
            parameters.Add("@Channels", channels.Value);
        }
        if (!string.IsNullOrWhiteSpace(category))
        {
            where.Add("category = @Category");
            parameters.Add("@Category", category);
        }

        string whereClause = where.Count > 0 ? "WHERE " + string.Join(" AND ", where) : "";
        string sql = $"SELECT COUNT(*) FROM audio_files {whereClause};";

        return connection.ExecuteScalar<int>(sql, parameters);
    }

    /// <summary>
    /// 获取所有唯一的分类值
    /// </summary>
    public static IEnumerable<string> GetAllCategories(string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        const string sql = "SELECT DISTINCT category FROM audio_files WHERE category IS NOT NULL AND category != '' ORDER BY category;";
        return connection.Query<string>(sql);
    }

    /// <summary>
    /// 返回所有唯一目录路径及其文件计数，用于构建目录树
    /// </summary>
    public static List<(string Directory, int FileCount)> GetUniqueDirectories(string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        const string sql = "SELECT directory, COUNT(*) AS file_count FROM audio_files GROUP BY directory ORDER BY directory;";
        return connection.Query<(string Directory, int FileCount)>(sql).ToList();
    }

    /// <summary>
    /// 解析 Tags 字段，返回每个标签及其关联的文件计数
    /// </summary>
    public static Dictionary<string, int> GetTagCounts(string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        const string sql = "SELECT tags FROM audio_files WHERE tags IS NOT NULL AND tags != '';";
        IEnumerable<string> rows = connection.Query<string>(sql);
        Dictionary<string, int> counts = new(StringComparer.OrdinalIgnoreCase);
        foreach (string row in rows)
        {
            if (string.IsNullOrWhiteSpace(row)) continue;
            foreach (string part in row.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrWhiteSpace(part))
                {
                    counts.TryGetValue(part, out int current);
                    counts[part] = current + 1;
                }
            }
        }
        return counts;
    }

    /// <summary>
    /// 解析 Tags 字段，返回所有唯一的标签
    /// </summary>
    public static IEnumerable<string> GetAllTags(string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        const string sql = "SELECT tags FROM audio_files WHERE tags IS NOT NULL AND tags != '';";
        IEnumerable<string> rows = connection.Query<string>(sql);
        HashSet<string> allTags = new(StringComparer.OrdinalIgnoreCase);
        foreach (string row in rows)
        {
            if (string.IsNullOrWhiteSpace(row)) continue;
            foreach (string part in row.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrWhiteSpace(part))
                    allTags.Add(part);
            }
        }
        return allTags.OrderBy(k => k, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 更新音频文件的可编辑字段
    /// </summary>
    public static bool UpdateEntry(AudioFileMeta meta, string databaseName = "default")
    {
        try
        {
            using IDbConnection connection = GetConnection(databaseName);
            connection.Open();
            const string sql = """
                                  UPDATE audio_files SET
                                      rating = @Rating,
                                      notes = @Notes,
                                      keywords = @Keywords,
                                      tags = @Tags,
                                      category = @Category,
                                      subcategory = @Subcategory,
                                      description = @Description,
                                      comments = @Comments,
                                      fx_name = @FxName,
                                      genre = @Genre,
                                      style = @Style,
                                      mood = @Mood,
                                      library = @Library,
                                      project_name = @ProjectName,
                                      designer = @Designer,
                                      recordist = @Recordist,
                                      publisher = @Publisher,
                                      manufacturer = @Manufacturer,
                                      microphone = @Microphone,
                                      location = @Location,
                                      bpm = @Bpm,
                                      frame_rate = @FrameRate,
                                      timecode = @Timecode,
                                      cat_id = @CatId,
                                      category_full = @CategoryFull,
                                      artist = @Artist,
                                      composer = @Composer,
                                      originator = @BwfOriginator,
                                      originator_ref = @BwfOriginatorRef,
                                      cd_title = @CdTitle,
                                      track_title = @TrackTitle,
                                      track_number = @TrackNumber,
                                      disk_number = @DiskNumber,
                                      episode = @Episode,
                                      scene = @Scene,
                                      take = @Take,
                                      tape = @Tape,
                                      cue_number = @CueNumber,
                                      sync_point = @SyncPoint,
                                      release_date = @ReleaseDate,
                                      track_year = @TrackYear,
                                      is_edited = @IsEdited,
                                      is_split = @IsSplit,
                                      [group] = @Group,
                                      markers = @Markers,
                                      copyright = @Copyright,
                                      coding_history = @BwfCodingHistory,
                                      mic_perspective = @MicPerspective,
                                      channel_layout = @ChannelLayout,
                                      user1 = @User1,
                                      user2 = @User2,
                                      user3 = @User3,
                                      user4 = @User4,
                                      user5 = @User5,
                                      user6 = @User6,
                                      user7 = @User7,
                                      user8 = @User8
                                  WHERE id = @Id;
                              """;
            connection.Execute(sql, meta);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    #endregion

    #region Artwork
    
    /// <summary>
    /// 计算 artwork 数据的 Blake3 指纹
    /// </summary>
    static string ComputeArtworkFingerprint(byte[] data)
    {
        return Hasher.Hash(data).ToString().ToLowerInvariant();
    }
    
    /// <summary>
    /// 确保 artwork 数据已存入 artworks 表（指纹不存在时插入）
    /// </summary>
    static void EnsureArtwork(IDbConnection connection, IDbTransaction? transaction, string fingerprint, byte[] data)
    {
        const string sql = "INSERT OR IGNORE INTO artworks (fingerprint, data) VALUES (@Fingerprint, @Data);";
        connection.Execute(sql, new { Fingerprint = fingerprint, Data = data }, transaction);
    }
    
    /// <summary>
    /// 根据指纹获取 artwork 原始数据
    /// </summary>
    public static byte[]? GetArtworkData(string fingerprint, string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        const string sql = "SELECT data FROM artworks WHERE fingerprint = @Fingerprint;";
        return connection.ExecuteScalar<byte[]>(sql, new { Fingerprint = fingerprint });
    }
    
    /// <summary>
    /// 清理 artworks 表中无 audio_files 引用的孤儿记录
    /// </summary>
    /// <returns>删除的记录数</returns>
    public static int DeleteOrphanedArtworks(string databaseName = "default")
    {
        using IDbConnection connection = GetConnection(databaseName);
        connection.Open();
        const string sql = """
                               DELETE FROM artworks
                               WHERE fingerprint NOT IN (
                                   SELECT DISTINCT artwork_fingerprint
                                   FROM audio_files
                                   WHERE artwork_fingerprint IS NOT NULL
                               );
                           """;
        return connection.Execute(sql);
    }
    
    #endregion
}
