using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Materials;

public class MaterialService(AppDbContext db)
{
    /// <summary>Lists all materials, active ones first.</summary>
    public Task<List<Material>> GetAllAsync() =>
        db.Materials.AsNoTracking()
            .OrderByDescending(m => m.IsActive).ThenBy(m => m.Type).ThenBy(m => m.Color).ThenBy(m => m.Brand)
            .ToListAsync();

    public Task<Material?> FindAsync(int id) =>
        db.Materials.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);

    /// <summary>Creates a material when <paramref name="id"/> is null, otherwise updates the existing one.</summary>
    public async Task<SaveResult> SaveAsync(int? id, MaterialInput input)
    {
        var material = id is null ? new Material() : await db.Materials.FindAsync(id);
        if (material is null)
        {
            return SaveResult.NotFound;
        }

        var type = input.Type!.Trim();
        var color = input.Color!.Trim();
        var brand = input.Brand?.Trim() ?? "";
        if (await db.Materials.AnyAsync(m =>
                m.Type == type && m.Color == color && m.Brand == brand && m.Id != material.Id))
        {
            return SaveResult.Duplicate;
        }

        input.ApplyTo(material);
        if (id is null)
        {
            db.Materials.Add(material);
        }

        await db.SaveChangesAsync();
        return SaveResult.Saved;
    }

    public async Task<bool> SetActiveAsync(int id, bool isActive) =>
        await db.Materials.Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsActive, isActive)) > 0;
}
