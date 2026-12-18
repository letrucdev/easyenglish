using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EasyEnglish.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialNotebook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Items",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kind = table.Column<string>(type: "TEXT", nullable: false),
                    Term = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    NormalizedTerm = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Meaning = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    ExplanationJson = table.Column<string>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<long>(type: "INTEGER", nullable: false, defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                    table.CheckConstraint("CK_Items_Kind", "\"Kind\" IN ('Word', 'Phrase', 'Sentence', 'Structure', 'Grammar', 'Tense')");
                });

            migrationBuilder.CreateTable(
                name: "Contexts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ItemId = table.Column<long>(type: "INTEGER", nullable: false),
                    Sentence = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    SurfaceForm = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    SourceApp = table.Column<string>(type: "TEXT", maxLength: 260, nullable: true),
                    CapturedAt = table.Column<long>(type: "INTEGER", nullable: false, defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contexts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contexts_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Contexts_ItemId",
                table: "Contexts",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_Kind_NormalizedTerm",
                table: "Items",
                columns: new[] { "Kind", "NormalizedTerm" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Contexts");

            migrationBuilder.DropTable(
                name: "Items");
        }
    }
}
