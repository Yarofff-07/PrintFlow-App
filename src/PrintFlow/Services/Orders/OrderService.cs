using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Files;
using PrintFlow.Services.Pricing;

namespace PrintFlow.Services.Orders;

public class OrderService(AppDbContext db, ModelFileStorage files)
{
    /// <summary>Lists orders, newest first, optionally only those with the given status.</summary>
    public Task<List<Order>> GetListAsync(OrderStatus? status = null) =>
        db.Orders.AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items)
            .Where(o => status == null || o.Status == status)
            .OrderByDescending(o => o.Id)
            .ToListAsync();

    /// <summary>Returns the order with its customer, items and history, newest history entries first.</summary>
    public Task<Order?> FindAsync(int id) =>
        db.Orders.AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Items.OrderBy(i => i.Id)).ThenInclude(i => i.Material)
            .Include(o => o.Items.OrderBy(i => i.Id)).ThenInclude(i => i.Printer)
            .Include(o => o.Items.OrderBy(i => i.Id)).ThenInclude(i => i.ModelFile)
            .Include(o => o.Items.OrderBy(i => i.Id)).ThenInclude(i => i.PrintJobs.OrderBy(j => j.Id)).ThenInclude(j => j.Printer)
            .Include(o => o.StatusHistory.OrderByDescending(c => c.Id))
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id);

    /// <summary>Creates a new order. Returns null when there is no such customer.</summary>
    public async Task<Order?> CreateAsync(OrderInput input)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == input.CustomerId))
        {
            return null;
        }

        var order = new Order { Status = OrderStatus.New, CreatedAtUtc = DateTime.UtcNow };
        input.ApplyTo(order);
        order.StatusHistory.Add(new OrderStatusChange { ToStatus = OrderStatus.New, ChangedAtUtc = order.CreatedAtUtc });
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    public async Task<OrderResult> UpdateAsync(int id, OrderInput input)
    {
        var order = await db.Orders.FindAsync(id);
        if (CheckEditable(order) is { } problem)
        {
            return problem;
        }

        if (!await db.Customers.AnyAsync(c => c.Id == input.CustomerId))
        {
            return OrderResult.InvalidCustomer;
        }

        input.ApplyTo(order!);
        return await SaveAsync();
    }

    /// <summary>Adds an item when <paramref name="itemId"/> is null, otherwise updates the existing one.</summary>
    public async Task<OrderResult> SaveItemAsync(int orderId, int? itemId, OrderItemInput input)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.PrintJobs).FirstOrDefaultAsync(o => o.Id == orderId);
        if (CheckEditable(order) is { } problem)
        {
            return problem;
        }

        var item = itemId is null ? new OrderItem() : order!.Items.FirstOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return OrderResult.NotFound;
        }

        if (item.PrintJobs.Any(j => j.HoldsUnits))
        {
            return OrderResult.HasJobs;
        }

        // A deactivated material is not offered for new items, but an item that already uses it may keep it.
        var keptMaterialId = itemId is null ? (int?)null : item.MaterialId;
        if (!await db.Materials.AnyAsync(m => m.Id == input.MaterialId && (m.IsActive || m.Id == keptMaterialId)))
        {
            return OrderResult.InvalidMaterial;
        }

        var keptPrinterId = itemId is null ? null : item.PrinterId;
        if (!await db.Printers.AnyAsync(p => p.Id == input.PrinterId && (p.IsActive || p.Id == keptPrinterId)))
        {
            return OrderResult.InvalidPrinter;
        }

        input.ApplyTo(item);
        if (itemId is null)
        {
            order!.Items.Add(item);
        }

        // The item's data changed, so its price is calculated again with the current rates.
        var settings = await GetSettingsAsync();
        item.Cost = PriceCalculator.Calculate(
            item,
            await db.Materials.SingleAsync(m => m.Id == item.MaterialId),
            await db.Printers.SingleAsync(p => p.Id == item.PrinterId),
            settings,
            DateTime.UtcNow);
        if (order!.Status == OrderStatus.New)
        {
            order.MinimumPrice = settings.MinimumOrderPrice;
        }

        TouchOrder(order);
        return await SaveAsync();
    }

    public async Task<OrderResult> DeleteItemAsync(int orderId, int itemId)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.ModelFile).Include(o => o.Items).ThenInclude(i => i.PrintJobs).FirstOrDefaultAsync(o => o.Id == orderId);
        if (CheckEditable(order) is { } problem)
        {
            return problem;
        }

        if (order!.Items.FirstOrDefault(i => i.Id == itemId) is not { } item)
        {
            return OrderResult.NotFound;
        }

        // Even failed or cancelled jobs are history that refers to the item.
        if (item.PrintJobs.Count > 0)
        {
            return OrderResult.HasJobs;
        }

        var storedFileName = item.ModelFile?.StoredFileName;
        db.OrderItems.Remove(item);
        var result = await SaveAsync();
        if (result == OrderResult.Done && storedFileName is not null)
        {
            files.Delete(storedFileName);
        }

        return result;
    }

    /// <summary>Calculates every item price again with the current rates. Only new orders: scheduling fixes the price.</summary>
    public async Task<OrderResult> RecalculateAsync(int orderId)
    {
        var order = await LoadForPricingAsync(orderId);
        if (order is null)
        {
            return OrderResult.NotFound;
        }

        if (order.Status != OrderStatus.New)
        {
            return OrderResult.Locked;
        }

        if (await PriceAllAsync(order) is { } problem)
        {
            return problem;
        }

        TouchOrder(order);
        return await SaveAsync();
    }

    /// <summary>Moves the order to another status if the rules allow it, and records the change.</summary>
    public async Task<OrderResult> ChangeStatusAsync(int orderId, OrderStatus to, string? note)
    {
        var order = await LoadForPricingAsync(orderId);
        if (order is null)
        {
            return OrderResult.NotFound;
        }

        if (!OrderStatusRules.CanChange(order.Status, to))
        {
            return OrderResult.TransitionNotAllowed;
        }

        if (to == OrderStatus.Scheduled && order.Items.Count == 0)
        {
            return OrderResult.NoItems;
        }

        var jobs = order.Items.SelectMany(i => i.PrintJobs).ToList();
        switch (to)
        {
            case OrderStatus.New when jobs.Any(j => j.HoldsUnits):
                return OrderResult.HasJobs;
            case OrderStatus.Completed when jobs.Any(j => j.IsOpen) || order.Items.Any(i => i.PrintedQuantity < i.Quantity):
                return OrderResult.NotPrinted;
            case OrderStatus.Cancelled when jobs.Any(j => j.Status == PrintJobStatus.Printing):
                return OrderResult.PrintingNow;
            case OrderStatus.Cancelled:
                foreach (var job in jobs.Where(j => j.Status == PrintJobStatus.Queued))
                {
                    job.Status = PrintJobStatus.Cancelled;
                    job.FinishedAtUtc = DateTime.UtcNow;
                }

                break;
        }

        // Scheduling fixes the price: it is calculated once more with the current rates and then kept.
        if (to == OrderStatus.Scheduled && await PriceAllAsync(order) is { } problem)
        {
            return problem;
        }

        order.StatusHistory.Add(new OrderStatusChange
        {
            FromStatus = order.Status,
            ToStatus = to,
            ChangedAtUtc = DateTime.UtcNow,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
        });
        order.Status = to;
        return await SaveAsync();
    }

    private Task<Order?> LoadForPricingAsync(int orderId) =>
        db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Material)
            .Include(o => o.Items).ThenInclude(i => i.Printer)
            .Include(o => o.Items).ThenInclude(i => i.PrintJobs)
            .FirstOrDefaultAsync(o => o.Id == orderId);

    /// <summary>Prices all items of an order loaded with materials and printers. Returns NoPrinter if an item has none.</summary>
    private async Task<OrderResult?> PriceAllAsync(Order order)
    {
        if (order.Items.Any(i => i.Printer is null))
        {
            return OrderResult.NoPrinter;
        }

        var settings = await GetSettingsAsync();
        var now = DateTime.UtcNow;
        foreach (var item in order.Items)
        {
            item.Cost = PriceCalculator.Calculate(item, item.Material, item.Printer!, settings, now);
        }

        order.MinimumPrice = settings.MinimumOrderPrice;
        return null;
    }

    /// <summary>Until the rates are saved for the first time, every rate is zero.</summary>
    private async Task<PricingSettings> GetSettingsAsync() =>
        await db.PricingSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == PricingSettings.SingleId) ?? new PricingSettings();

    /// <summary>
    /// Makes the save include the order row, so its status token is checked: a price must not be
    /// changed by a request that started before the order was scheduled.
    /// </summary>
    private void TouchOrder(Order order) => db.Entry(order).Property(o => o.Status).IsModified = true;

    private static OrderResult? CheckEditable(Order? order) => order switch
    {
        null => OrderResult.NotFound,
        _ when !OrderStatusRules.CanEdit(order.Status) => OrderResult.Locked,
        _ => null,
    };

    private async Task<OrderResult> SaveAsync()
    {
        try
        {
            await db.SaveChangesAsync();
            return OrderResult.Done;
        }
        catch (DbUpdateConcurrencyException)
        {
            return OrderResult.Conflict;
        }
    }
}
