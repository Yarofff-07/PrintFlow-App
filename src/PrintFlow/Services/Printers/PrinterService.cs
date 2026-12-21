using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Printers;

public class PrinterService(AppDbContext db)
{
    /// <summary>Lists all printers, active ones first.</summary>
    public Task<List<Printer>> GetAllAsync() =>
        db.Printers.AsNoTracking().OrderByDescending(p => p.IsActive).ThenBy(p => p.Name).ToListAsync();

    public Task<Printer?> FindAsync(int id) =>
        db.Printers.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

    /// <summary>Creates a printer when <paramref name="id"/> is null, otherwise updates the existing one.</summary>
    public async Task<SaveResult> SaveAsync(int? id, PrinterInput input)
    {
        var printer = id is null ? new Printer() : await db.Printers.FindAsync(id);
        if (printer is null)
        {
            return SaveResult.NotFound;
        }

        var name = input.Name!.Trim();
        if (await db.Printers.AnyAsync(p => p.Name == name && p.Id != printer.Id))
        {
            return SaveResult.Duplicate;
        }

        input.ApplyTo(printer);
        if (id is null)
        {
            db.Printers.Add(printer);
        }

        await db.SaveChangesAsync();
        return SaveResult.Saved;
    }

    public async Task<bool> SetActiveAsync(int id, bool isActive) =>
        await db.Printers.Where(p => p.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, isActive)) > 0;
}
