using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EasyEnglish.Core.Data;

public sealed class UnixMillisecondsConverter() : ValueConverter<DateTimeOffset, long>(
    value => value.ToUnixTimeMilliseconds(),
    stored => DateTimeOffset.FromUnixTimeMilliseconds(stored));