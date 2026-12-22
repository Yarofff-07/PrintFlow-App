using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace PrintFlow.Data;

/// <summary>SQLite does not store the kind of a date, so mark every loaded date as UTC.</summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
