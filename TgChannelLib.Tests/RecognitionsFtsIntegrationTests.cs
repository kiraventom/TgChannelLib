using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TgChannelLib.Model;
using Xunit;

namespace TgChannelLib.Tests;

/// <summary>
/// Интеграционные проверки FTS5-индекса «RecognitionsFts» на временной SQLite-базе:
/// настоящие миграции, триггеры и MATCH-запросы (без Telegram и без OCR).
/// </summary>
public sealed class RecognitionsFtsIntegrationTests : IDisposable
{
    private readonly string _dbPath;
    private readonly DbContextOptions<ChannelContext> _options;
    private int _nextPostTelegramId = 1000;
    private long _nextMediaTelegramId = 5000;

    private readonly int _coffeeId;
    private readonly int _post5Id;
    private readonly int _newsId;
    private readonly int _arabicaId;
    private readonly int _promoId;

    public RecognitionsFtsIntegrationTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"tgchannellib_fts_{Guid.NewGuid():N}.db");
        _options = new DbContextOptionsBuilder<ChannelContext>()
            .UseSqlite($"Data Source={_dbPath};")
            .Options;

        using var ctx = new ChannelContext(_options);
        ctx.Database.Migrate();

        _coffeeId = AddRecognition(ctx, "скидка на кофе сегодня", 0.90f);
        _post5Id = AddRecognition(ctx, "Пост Номер 5 Текст", 0.70f);
        _newsId = AddRecognition(ctx, "новости", 0.60f);
        _arabicaId = AddRecognition(ctx, "кофе \"Арабика\" - 50% скидка", 0.95f);
        _promoId = AddRecognition(ctx, "акция: кофе* - 50% скидка", 0.80f);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        TryDelete(_dbPath);
        TryDelete(_dbPath + "-wal");
        TryDelete(_dbPath + "-shm");
        TryDelete(_dbPath + "-journal");
    }

    [Fact]
    public void Match_By_Three_Char_Substring_Finds_Cyrillic_Word()
    {
        var expected = new[] { _coffeeId, _arabicaId, _promoId }.OrderBy(id => id).ToArray();

        Assert.Equal(expected, MatchIds("\"коф\""));
    }

    [Fact]
    public void BuildMatchQuery_UpperCase_Prompt_Finds_Same_Rows()
    {
        var query = RecognitionFts.BuildMatchQuery("КОФЕ");

        Assert.NotNull(query);
        Assert.Equal(MatchIds("\"коф\""), MatchIds(query));
    }

    [Fact]
    public void Match_Phrase_Finds_Adjacent_Words()
    {
        var query = RecognitionFts.BuildMatchQuery("скидка на кофе");

        Assert.NotNull(query);
        Assert.Equal(new[] { _coffeeId }, MatchIds(query));
    }

    [Fact]
    public void Match_NonAdjacent_Words_Finds_Nothing()
    {
        var query = RecognitionFts.BuildMatchQuery("скидка кофе");

        Assert.NotNull(query);
        Assert.Empty(MatchIds(query));
    }

    [Fact]
    public void BuildMatchQuery_Escapes_Quotes_And_Special_Chars_For_Match()
    {
        var withQuotes = RecognitionFts.BuildMatchQuery("кофе \"Арабика\"");
        var withSpecials = RecognitionFts.BuildMatchQuery("кофе* - 50%");

        Assert.NotNull(withQuotes);
        Assert.NotNull(withSpecials);
        Assert.Equal(new[] { _arabicaId }, MatchIds(withQuotes));
        Assert.Equal(new[] { _promoId }, MatchIds(withSpecials));
    }

    [Theory]
    [InlineData("кофе AND")]
    [InlineData("кофе OR новости")]
    [InlineData("кофе: новости")]
    [InlineData("кофе - новости")]
    [InlineData("кофе ^ новости")]
    [InlineData("кофе\"фе")]
    [InlineData("кофе*")]
    [InlineData("100%_")]
    public void Match_With_Escaped_Special_Characters_Does_Not_Throw(string prompt)
    {
        var query = RecognitionFts.BuildMatchQuery(prompt);

        Assert.NotNull(query);
        var ids = MatchIds(query);
        Assert.NotNull(ids);
    }

    [Fact]
    public void Ef_Insert_Is_Indexed_By_Trigger()
    {
        int id;
        using (var ctx = new ChannelContext(_options))
        {
            id = AddRecognition(ctx, "Триггерная вставка про кофе", 0.50f);
        }

        Assert.Equal(new[] { id }, MatchIds("\"триггерная\""));
    }

    [Fact]
    public void Ef_Update_Reindexes_Row()
    {
        int id;
        using (var ctx = new ChannelContext(_options))
        {
            id = AddRecognition(ctx, "старый текст про кофе", 0.50f);
        }
        Assert.Equal(new[] { id }, MatchIds("\"старый\""));

        using (var ctx = new ChannelContext(_options))
        {
            var rec = ctx.Recognitions.Single(r => r.RecognitionId == id);
            rec.Text = "обновлённый текст про чай";
            ctx.SaveChanges();
        }

        Assert.Empty(MatchIds("\"старый\""));
        Assert.Equal(new[] { id }, MatchIds("\"обновлённый\""));
    }

    [Fact]
    public void Ef_Delete_Removes_Row_From_Index()
    {
        int id;
        using (var ctx = new ChannelContext(_options))
        {
            id = AddRecognition(ctx, "удаляемый текст про кофе", 0.50f);
        }
        Assert.Equal(new[] { id }, MatchIds("\"удаляемый\""));

        using (var ctx = new ChannelContext(_options))
        {
            var rec = ctx.Recognitions.Single(r => r.RecognitionId == id);
            ctx.Recognitions.Remove(rec);
            ctx.SaveChanges();
        }

        Assert.Empty(MatchIds("\"удаляемый\""));
        Assert.Equal(CountRecognitions(), CountFts());
    }

    [Fact]
    public void Index_Count_Matches_Recognitions_And_Integrity_Check_Passes()
    {
        using (var ctx = new ChannelContext(_options))
        {
            var inserted = AddRecognition(ctx, "проверка целостности индекса", 0.50f);
            var news = ctx.Recognitions.Single(r => r.RecognitionId == _newsId);
            news.Text = "свежие заголовки";

            var toDelete = ctx.Recognitions.Single(r => r.RecognitionId == inserted);
            ctx.Recognitions.Remove(toDelete);

            ctx.SaveChanges();
        }

        Assert.Equal(CountRecognitions(), CountFts());
        AssertIntegrityCheckPasses();
    }

    private int AddRecognition(ChannelContext ctx, string text, float confidence)
    {
        var post = new Post
        {
            DirPath = $"/b/day/post_{Guid.NewGuid():N}",
            TelegramId = _nextPostTelegramId++,
            DT = DateTime.UtcNow,
            Text = "caption",
        };
        var media = new Media
        {
            TelegramId = _nextMediaTelegramId++,
            DT = post.DT,
            FilePath = "/f/x.jpg",
            Type = MediaType.Photo,
        };
        var recognition = new Recognition { Text = text, Confidence = confidence };
        media.Recognitions.Add(recognition);
        post.Media.Add(media);
        ctx.Posts.Add(post);
        ctx.SaveChanges();
        return recognition.RecognitionId;
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={_dbPath};");
        connection.Open();
        return connection;
    }

    private int[] MatchIds(string matchExpression)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT r."RecognitionId"
            FROM "RecognitionsFts"
            JOIN "Recognitions" r ON r."RecognitionId" = "RecognitionsFts".rowid
            WHERE "RecognitionsFts" MATCH $q
            ORDER BY r."RecognitionId"
            """;
        cmd.Parameters.AddWithValue("$q", matchExpression);
        var ids = new List<int>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            ids.Add(reader.GetInt32(0));
        return ids.ToArray();
    }

    private long CountRecognitions() => ScalarLong("""SELECT count(*) FROM "Recognitions" """);

    private long CountFts() => ScalarLong("""SELECT count(*) FROM "RecognitionsFts" """);

    private long ScalarLong(string sql)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private void ExecuteSql(string sql)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private void AssertIntegrityCheckPasses()
    {
        ExecuteSql("""INSERT INTO "RecognitionsFts"("RecognitionsFts") VALUES('integrity-check');""");
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // временный файл в %TEMP% — не роняем тест из-за того, что ОС ещё держит файл
        }
    }
}

/// <summary>
/// Миграция <c>AddRecognitionFts</c> поверх уже заполненной базы: строки, вставленные до появления
/// FTS-индекса, должны попасть в индекс через <c>rebuild</c>.
/// </summary>
public sealed class RecognitionsFtsMigrationTests : IDisposable
{
    private const string LastMigrationBeforeFts = "20260121235750_Mgrtn1";

    private readonly string _dbPath;
    private readonly DbContextOptions<ChannelContext> _options;
    private int _nextPostTelegramId = 1000;
    private long _nextMediaTelegramId = 5000;

    public RecognitionsFtsMigrationTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"tgchannellib_fts_migration_{Guid.NewGuid():N}.db");
        _options = new DbContextOptionsBuilder<ChannelContext>()
            .UseSqlite($"Data Source={_dbPath};")
            .Options;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        TryDelete(_dbPath);
        TryDelete(_dbPath + "-wal");
        TryDelete(_dbPath + "-shm");
        TryDelete(_dbPath + "-journal");
    }

    [Fact]
    public void Migrate_Over_Populated_Database_Rebuilds_Index_For_Existing_Rows()
    {
        using var ctx = new ChannelContext(_options);

        var migrator = ctx.GetService<IMigrator>();
        migrator.Migrate(LastMigrationBeforeFts);

        var appliedBefore = ctx.Database.GetAppliedMigrations().ToList();
        Assert.Equal(2, appliedBefore.Count);
        Assert.EndsWith("Initial", appliedBefore[0]);
        Assert.EndsWith("Mgrtn1", appliedBefore[1]);
        Assert.Equal(0, ScalarLong(
            """SELECT count(*) FROM sqlite_master WHERE name IN ('RecognitionsFts','Recognitions_ai','Recognitions_ad','Recognitions_au')"""));

        // Строки появляются в базе до создания FTS-индекса.
        var coffeeId = AddRecognition(ctx, "скидка на кофе сегодня", 0.90f);
        var arabicaId = AddRecognition(ctx, "кофе \"Арабика\" - 50% скидка", 0.95f);
        var newsId = AddRecognition(ctx, "новости", 0.60f);

        ctx.Database.Migrate();

        var appliedAfter = ctx.Database.GetAppliedMigrations().ToList();
        Assert.Equal(4, appliedAfter.Count);
        Assert.EndsWith("AddRecognitionFts", appliedAfter[^1]);

        var expected = new[] { coffeeId, arabicaId }.OrderBy(id => id).ToArray();
        var ids = MatchIds("\"коф\"");
        Assert.Equal(expected, ids);
        Assert.DoesNotContain(newsId, ids);

        Assert.Equal(ScalarLong("""SELECT count(*) FROM "Recognitions" """), ScalarLong("""SELECT count(*) FROM "RecognitionsFts" """));
        ExecuteSql("""INSERT INTO "RecognitionsFts"("RecognitionsFts") VALUES('integrity-check');""");
    }

    private int AddRecognition(ChannelContext ctx, string text, float confidence)
    {
        var post = new Post
        {
            DirPath = $"/b/day/post_{Guid.NewGuid():N}",
            TelegramId = _nextPostTelegramId++,
            DT = DateTime.UtcNow,
            Text = "caption",
        };
        var media = new Media
        {
            TelegramId = _nextMediaTelegramId++,
            DT = post.DT,
            FilePath = "/f/x.jpg",
            Type = MediaType.Photo,
        };
        var recognition = new Recognition { Text = text, Confidence = confidence };
        media.Recognitions.Add(recognition);
        post.Media.Add(media);
        ctx.Posts.Add(post);
        ctx.SaveChanges();
        return recognition.RecognitionId;
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={_dbPath};");
        connection.Open();
        return connection;
    }

    private int[] MatchIds(string matchExpression)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT r."RecognitionId"
            FROM "RecognitionsFts"
            JOIN "Recognitions" r ON r."RecognitionId" = "RecognitionsFts".rowid
            WHERE "RecognitionsFts" MATCH $q
            ORDER BY r."RecognitionId"
            """;
        cmd.Parameters.AddWithValue("$q", matchExpression);
        var ids = new List<int>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            ids.Add(reader.GetInt32(0));
        return ids.ToArray();
    }

    private long ScalarLong(string sql)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        return Convert.ToInt64(cmd.ExecuteScalar());
    }

    private void ExecuteSql(string sql)
    {
        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // временный файл в %TEMP% — не роняем тест из-за того, что ОС ещё держит файл
        }
    }
}
