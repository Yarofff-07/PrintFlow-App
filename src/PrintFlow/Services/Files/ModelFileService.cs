using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Orders;

namespace PrintFlow.Services.Files;

/// <summary>Attaches, replaces and removes the STL file of an order item.</summary>
public class ModelFileService(AppDbContext db, ModelFileStorage storage)
{
    /// <summary>Returns the item with its order, material and file, or null if the item is not in that order.</summary>
    public Task<OrderItem?> FindItemAsync(int orderId, int itemId) =>
        db.OrderItems.AsNoTracking()
            .Include(i => i.Order)
            .Include(i => i.Material)
            .Include(i => i.ModelFile)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.OrderId == orderId);

    /// <summary>Returns the path and download name of the item's file, or null if it has none.</summary>
    public async Task<(string Path, string FileName)?> FindDownloadAsync(int orderId, int itemId)
    {
        var file = await db.ModelFiles.AsNoTracking()
            .FirstOrDefaultAsync(f => f.OrderItemId == itemId && f.OrderItem.OrderId == orderId);
        if (file is null)
        {
            return null;
        }

        var path = storage.GetPath(file.StoredFileName);
        return File.Exists(path) ? (path, file.OriginalFileName) : null;
    }

    /// <summary>Saves the file and attaches it to the item, replacing the previous one.</summary>
    public async Task<FileResult> UploadAsync(int orderId, int itemId, Stream content, string fileName)
    {
        var item = await db.OrderItems.Include(i => i.Order).Include(i => i.ModelFile)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.OrderId == orderId);
        if (item is null)
        {
            return FileResult.NotFound;
        }

        if (!OrderStatusRules.CanEdit(item.Order.Status))
        {
            return FileResult.Locked;
        }

        var stored = await storage.SaveAsync(content, fileName);
        if (stored.Result != FileResult.Done)
        {
            return stored.Result;
        }

        var previousName = item.ModelFile?.StoredFileName;
        item.ModelFile ??= new ModelFile();
        item.ModelFile.OriginalFileName = CleanFileName(fileName);
        item.ModelFile.StoredFileName = stored.StoredFileName!;
        item.ModelFile.SizeBytes = stored.SizeBytes;
        item.ModelFile.UploadedAtUtc = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            storage.Delete(stored.StoredFileName!);
            throw;
        }

        // Only now is the old file no longer referenced.
        if (previousName is not null)
        {
            storage.Delete(previousName);
        }

        return FileResult.Done;
    }

    public async Task<FileResult> DeleteAsync(int orderId, int itemId)
    {
        var item = await db.OrderItems.Include(i => i.Order).Include(i => i.ModelFile)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.OrderId == orderId);
        if (item?.ModelFile is null)
        {
            return FileResult.NotFound;
        }

        if (!OrderStatusRules.CanEdit(item.Order.Status))
        {
            return FileResult.Locked;
        }

        var storedName = item.ModelFile.StoredFileName;
        db.ModelFiles.Remove(item.ModelFile);
        await db.SaveChangesAsync();
        storage.Delete(storedName);
        return FileResult.Done;
    }

    /// <summary>Keeps only the name part, because some browsers send a full path.</summary>
    private static string CleanFileName(string fileName)
    {
        var name = Path.GetFileName(fileName.Replace('\\', '/').Split('/').Last()).Trim();
        return name.Length <= 255 ? name : name[^255..];
    }
}
