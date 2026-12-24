using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;

namespace PrintFlow.Tests;

/// <summary>An empty in-memory SQLite database built from the real migrations.</summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDatabase()
    {
        _connection.Open();
        using var db = CreateContext();
        db.Database.Migrate();
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection, sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            .Options);

    public void Dispose() => _connection.Dispose();
}
