using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EasyEnglish.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReviewScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MemoryHookJson",
                table: "Items",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Cards",
                columns: table => new
                {
                    ItemId = table.Column<long>(type: "INTEGER", nullable: false),
                    State = table.Column<string>(type: "TEXT", nullable: false),
                    Step = table.Column<int>(type: "INTEGER", nullable: true),
                    Stability = table.Column<double>(type: "REAL", nullable: true),
                    Difficulty = table.Column<double>(type: "REAL", nullable: true),
                    Due = table.Column<long>(type: "INTEGER", nullable: false),
                    LastReview = table.Column<long>(type: "INTEGER", nullable: true),
                    Reps = table.Column<int>(type: "INTEGER", nullable: false),
                    Lapses = table.Column<int>(type: "INTEGER", nullable: false),
                    IsLeech = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cards", x => x.ItemId);
                    table.CheckConstraint("CK_Cards_State", "\"State\" IN ('New', 'Learning', 'Review', 'Relearning')");
                    table.ForeignKey(
                        name: "FK_Cards_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ReviewLogs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ItemId = table.Column<long>(type: "INTEGER", nullable: false),
                    Rating = table.Column<string>(type: "TEXT", nullable: false),
                    QuestionType = table.Column<string>(type: "TEXT", nullable: false),
                    ReviewedAt = table.Column<long>(type: "INTEGER", nullable: false),
                    ElapsedDays = table.Column<int>(type: "INTEGER", nullable: false),
                    ScheduledDays = table.Column<int>(type: "INTEGER", nullable: false),
                    StateBefore = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewLogs", x => x.Id);
                    table.CheckConstraint("CK_ReviewLogs_QuestionType", "\"QuestionType\" IN ('Meaning', 'Cloze', 'TypeWord', 'Lookup')");
                    table.CheckConstraint("CK_ReviewLogs_Rating", "\"Rating\" IN ('Again', 'Hard', 'Good', 'Easy')");
                    table.CheckConstraint("CK_ReviewLogs_StateBefore", "\"StateBefore\" IN ('New', 'Learning', 'Review', 'Relearning')");
                    table.ForeignKey(
                        name: "FK_ReviewLogs_Items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "Items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cards_Due",
                table: "Cards",
                column: "Due");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewLogs_ItemId",
                table: "ReviewLogs",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ReviewLogs_ReviewedAt",
                table: "ReviewLogs",
                column: "ReviewedAt");

            // Added by hand: every item saved in phase 1 gets a new card, so it enters the review queue.
            migrationBuilder.Sql("""
                INSERT INTO "Cards" ("ItemId", "State", "Step", "Due", "Reps", "Lapses", "IsLeech")
                SELECT "Id", 'New', 0, "CreatedAt", 0, 0, 0 FROM "Items";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Cards");

            migrationBuilder.DropTable(
                name: "ReviewLogs");

            migrationBuilder.DropColumn(
                name: "MemoryHookJson",
                table: "Items");
        }
    }
}
