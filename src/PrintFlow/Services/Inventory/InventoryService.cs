using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;

namespace PrintFlow.Services.Inventory;

/// <summary>
/// The only place that changes stock. Every change saves a transaction and the new balance
/// together, so a spool's balance always matches its history.
/// </summary>
public class InventoryService(AppDbContext db)
{
    /// <summary>Lists all spools, ones in use first.</summary>
    public Task<List<MaterialSpool>> GetSpoolsAsync() =>
        db.Spools.AsNoTracking().Include(s => s.Material)
            .OrderBy(s => s.IsArchived)
            .ThenBy(s => s.Material.Type).ThenBy(s => s.Material.Color).ThenBy(s => s.Material.Brand).ThenBy(s => s.Id)
            .ToListAsync();

    /// <summary>Returns the spool with its material and history, newest transactions first.</summary>
    public Task<MaterialSpool?> FindSpoolAsync(int id) =>
        db.Spools.AsNoTracking()
            .Include(s => s.Material)
            .Include(s => s.Transactions.OrderByDescending(t => t.Id))
            .FirstOrDefaultAsync(s => s.Id == id);

    /// <summary>Lists the available stock of every material, active materials first.</summary>
    public async Task<List<MaterialStock>> GetStockAsync()
    {
        var materials = await db.Materials.AsNoTracking()
            .OrderByDescending(m => m.IsActive).ThenBy(m => m.Type).ThenBy(m => m.Color).ThenBy(m => m.Brand)
            .ToListAsync();

        // Summed here because SQLite has no exact decimal type.
        var balances = await db.Spools.Where(s => !s.IsArchived)
            .Select(s => new { s.MaterialId, s.RemainingGrams })
            .ToListAsync();
        var totals = balances.GroupBy(b => b.MaterialId).ToDictionary(g => g.Key, g => g.Sum(b => b.RemainingGrams));

        return materials.Select(m => new MaterialStock(m, totals.GetValueOrDefault(m.Id))).ToList();
    }

    /// <summary>Adds a spool of an active material. Returns null when there is no such material.</summary>
    public async Task<MaterialSpool?> ReceiveAsync(ReceiveSpoolInput input)
    {
        if (!await db.Materials.AnyAsync(m => m.Id == input.MaterialId && m.IsActive))
        {
            return null;
        }

        var spool = new MaterialSpool
        {
            MaterialId = input.MaterialId!.Value,
            InitialGrams = input.Grams!.Value,
            ReceivedOn = input.ReceivedOn!.Value,
        };
        AddTransaction(spool, StockTransactionType.Receipt, input.Grams.Value, input.Note);
        db.Spools.Add(spool);
        await db.SaveChangesAsync();
        return spool;
    }

    public async Task<StockResult> ConsumeAsync(int spoolId, decimal grams, string? note)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(grams);

        var spool = await db.Spools.FindAsync(spoolId);
        if (Check(spool) is { } problem)
        {
            return problem;
        }

        return Consume(spool!, grams, note) ?? await SaveAsync();
    }

    /// <summary>
    /// Records a consumption on a tracked spool without saving, so that the caller saves it together
    /// with its own changes. Returns a problem, or null when the consumption was recorded.
    /// </summary>
    public static StockResult? Consume(MaterialSpool spool, decimal grams, string? note)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(grams);
        if (Check(spool) is { } problem)
        {
            return problem;
        }

        if (grams > spool.RemainingGrams)
        {
            return StockResult.InsufficientStock;
        }

        AddTransaction(spool, StockTransactionType.Consumption, -grams, note);
        return null;
    }

    /// <summary>Sets the balance to the measured weight and records the difference.</summary>
    public async Task<StockResult> AdjustAsync(int spoolId, decimal actualGrams, string note)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(actualGrams);

        var spool = await db.Spools.FindAsync(spoolId);
        if (Check(spool) is { } problem)
        {
            return problem;
        }

        var difference = actualGrams - spool!.RemainingGrams;
        if (difference == 0)
        {
            return StockResult.NoChange;
        }

        AddTransaction(spool, StockTransactionType.Adjustment, difference, note);
        return await SaveAsync();
    }

    public async Task<bool> SetArchivedAsync(int spoolId, bool isArchived) =>
        await db.Spools.Where(s => s.Id == spoolId)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.IsArchived, isArchived)) > 0;

    private static StockResult? Check(MaterialSpool? spool) => spool switch
    {
        null => StockResult.NotFound,
        { IsArchived: true } => StockResult.Archived,
        _ => null,
    };

    private static void AddTransaction(MaterialSpool spool, StockTransactionType type, decimal grams, string? note)
    {
        spool.RemainingGrams += grams;
        spool.Transactions.Add(new StockTransaction
        {
            Type = type,
            QuantityGrams = grams,
            CreatedAtUtc = DateTime.UtcNow,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
        });
    }

    private async Task<StockResult> SaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return StockResult.Done;
        }
        catch (DbUpdateConcurrencyException)
        {
            return StockResult.Conflict;
        }
    }
}
