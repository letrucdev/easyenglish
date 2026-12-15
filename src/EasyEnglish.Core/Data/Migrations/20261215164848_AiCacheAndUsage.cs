using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EasyEnglish.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AiCacheAndUsage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiResults",
                columns: table => new
                {
                    CacheKey = table.Column<string>(type: "TEXT", fixedLength: true, maxLength: 64, nullable: false),
                    Provider = table.Column<string>(type: "TEXT", nullable: false),
                    Model = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    PromptVersion = table.Column<int>(type: "INTEGER", nullable: false),
                    ResultJson = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false, defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiResults", x => x.CacheKey);
                    table.CheckConstraint("CK_AiResults_Provider", "\"Provider\" IN ('Anthropic', 'OpenAiCompatible', 'Gemini', 'Ollama')");
                });

            migrationBuilder.CreateTable(
                name: "AiUsage",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Provider = table.Column<string>(type: "TEXT", nullable: false),
                    Model = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    InputTokens = table.Column<long>(type: "INTEGER", nullable: false),
                    CachedInputTokens = table.Column<long>(type: "INTEGER", nullable: false),
                    OutputTokens = table.Column<long>(type: "INTEGER", nullable: false),
                    CostMicroUsd = table.Column<long>(type: "INTEGER", nullable: false),
                    PriceKnown = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false, defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiUsage", x => x.Id);
                    table.CheckConstraint("CK_AiUsage_Provider", "\"Provider\" IN ('Anthropic', 'OpenAiCompatible', 'Gemini', 'Ollama')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiUsage_CreatedAt",
                table: "AiUsage",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiResults");

            migrationBuilder.DropTable(
                name: "AiUsage");
        }
    }
}
