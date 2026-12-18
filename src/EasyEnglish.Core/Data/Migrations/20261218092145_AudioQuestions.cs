using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EasyEnglish.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class AudioQuestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReviewLogs_QuestionType",
                table: "ReviewLogs");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReviewLogs_QuestionType",
                table: "ReviewLogs",
                sql: "\"QuestionType\" IN ('Meaning', 'Cloze', 'TypeWord', 'Dictation', 'Speak', 'Lookup')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ReviewLogs_QuestionType",
                table: "ReviewLogs");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ReviewLogs_QuestionType",
                table: "ReviewLogs",
                sql: "\"QuestionType\" IN ('Meaning', 'Cloze', 'TypeWord', 'Lookup')");
        }
    }
}
