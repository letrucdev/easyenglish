using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EasyEnglish.Core.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchemaDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "ReviewedAt",
                table: "ReviewLogs",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "Items",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))");

            migrationBuilder.AlterColumn<long>(
                name: "CapturedAt",
                table: "Contexts",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))");

            migrationBuilder.AlterColumn<string>(
                name: "State",
                table: "Cards",
                type: "TEXT",
                nullable: false,
                defaultValue: "New",
                oldClrType: typeof(string),
                oldType: "TEXT");

            migrationBuilder.AlterColumn<int>(
                name: "Reps",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<int>(
                name: "Lapses",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "IsLeech",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<long>(
                name: "Due",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "AiUsage",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "AiResults",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "ReviewedAt",
                table: "ReviewLogs",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "Items",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))");

            migrationBuilder.AlterColumn<long>(
                name: "CapturedAt",
                table: "Contexts",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))");

            migrationBuilder.AlterColumn<string>(
                name: "State",
                table: "Cards",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldDefaultValue: "New");

            migrationBuilder.AlterColumn<int>(
                name: "Reps",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldDefaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "Lapses",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER",
                oldDefaultValue: 0);

            migrationBuilder.AlterColumn<bool>(
                name: "IsLeech",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<long>(
                name: "Due",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "AiUsage",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))");

            migrationBuilder.AlterColumn<long>(
                name: "CreatedAt",
                table: "AiResults",
                type: "INTEGER",
                nullable: false,
                defaultValueSql: "(CAST((julianday('now') - 2440587.5) * 86400000 AS INTEGER))",
                oldClrType: typeof(long),
                oldType: "INTEGER",
                oldDefaultValueSql: "(CAST(unixepoch('subsec') * 1000 AS INTEGER))");
        }
    }
}
