using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EasyEnglish.Core.Data;

// Constraint violations a caller maps to a documented outcome; every other failure keeps its exception.
internal static class SqliteErrors
{
    // Extended result codes: https://www.sqlite.org/rescode.html
    private const int ConstraintPrimaryKey = 1555;
    private const int ConstraintUnique = 2067;

    public static bool IsPrimaryKeyViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: ConstraintPrimaryKey };

    public static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException { SqliteExtendedErrorCode: ConstraintUnique };
}