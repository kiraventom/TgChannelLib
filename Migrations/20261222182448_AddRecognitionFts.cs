using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TgChannelLib.Migrations
{
    /// <inheritdoc />
    public partial class AddRecognitionFts : Migration
    {
        // Full-text index over Recognitions.Text (FTS5, external content, trigram tokenizer).
        // Модель EF не меняется: "RecognitionsFts" — виртуальная таблица FTS5 и триггеры
        // существуют только в SQL миграции. trigram даёт поиск по подстроке (аналог LIKE '%x%'),
        // но требует минимум 3 символа в запросе; синхронизацию с Recognitions ведут триггеры.
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE VIRTUAL TABLE IF NOT EXISTS "RecognitionsFts" USING fts5("Text", content='Recognitions', content_rowid='RecognitionId', tokenize='trigram');
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS "Recognitions_ai" AFTER INSERT ON "Recognitions" BEGIN
                    INSERT INTO "RecognitionsFts"(rowid, "Text") VALUES (new."RecognitionId", new."Text");
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS "Recognitions_ad" AFTER DELETE ON "Recognitions" BEGIN
                    INSERT INTO "RecognitionsFts"("RecognitionsFts", rowid, "Text") VALUES ('delete', old."RecognitionId", old."Text");
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER IF NOT EXISTS "Recognitions_au" AFTER UPDATE ON "Recognitions" BEGIN
                    INSERT INTO "RecognitionsFts"("RecognitionsFts", rowid, "Text") VALUES ('delete', old."RecognitionId", old."Text");
                    INSERT INTO "RecognitionsFts"(rowid, "Text") VALUES (new."RecognitionId", new."Text");
                END;
                """);

            // Первичное наполнение для баз, где распознавания уже есть: external-content FTS5
            // читает Recognitions сам, поэтому достаточно 'rebuild'.
            migrationBuilder.Sql("""
                INSERT INTO "RecognitionsFts"("RecognitionsFts") VALUES ('rebuild');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "Recognitions_au";
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "Recognitions_ad";
                """);
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS "Recognitions_ai";
                """);
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS "RecognitionsFts";
                """);
        }
    }
}
