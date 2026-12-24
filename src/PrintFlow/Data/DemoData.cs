using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Pricing;
using PrintFlow.Services.Queue;

namespace PrintFlow.Data;

/// <summary>
/// Fills an empty database with a believable workshop for demonstrations and acceptance:
/// 3 printers, 5 materials, 5 customers and 10 orders in every status. Everything goes through
/// the same services as the pages, so prices, the queue, the stock ledger and the history agree.
/// </summary>
public static class DemoData
{
    public static async Task<string> SeedAsync(IServiceProvider services)
    {
        var seeder = new Seeder(services);
        if (await seeder.Db(async db => await db.Printers.AnyAsync() || await db.Materials.AnyAsync() || await db.Orders.AnyAsync()))
        {
            return "У базі вже є дані. Демонстраційні дані додаються лише в порожню базу.";
        }

        await seeder.RunAsync();
        return "Демонстраційні дані додано: 3 принтери, 5 матеріалів, 5 клієнтів, 10 замовлень.";
    }

    private sealed class Seeder(IServiceProvider services)
    {
        private int _prusa, _bambu, _ender;
        private int _plaBlack, _plaWhite, _petgGrey, _petgOrange, _tpu;
        private int _spoolPlaBlack, _spoolPlaBlack2, _spoolPlaWhite, _spoolPetgGrey, _spoolPetgOrange, _spoolTpu;
        private readonly DateOnly _today = DateOnly.FromDateTime(DateTime.Today);

        public async Task RunAsync()
        {
            await AddCatalogAsync();
            var customers = await AddCustomersAsync();

            // Completed weeks ago, so the statistics have a history.
            var o1 = await AddOrderAsync(customers[0], _today.AddDays(-18), "Кріплення для камери відеоспостереження",
                Item("Кронштейн камери", _plaBlack, _prusa, 4, 95, 38, (80, 45, 60), labor: 10));
            await ScheduleAsync(o1.Order);
            await PrintAsync(o1.Items[0], _prusa, _spoolPlaBlack, 4, 160);
            await CompleteAsync(o1.Order, "Видано клієнту");
            await ShiftAsync(o1.Order, days: 20);

            var o2 = await AddOrderAsync(customers[1], _today.AddDays(-10), "Корпуси для датчиків температури",
                Item("Корпус датчика", _petgGrey, _bambu, 2, 180, 64, (110, 70, 40), labor: 15, extra: 12));
            await ScheduleAsync(o2.Order);
            await PrintAsync(o2.Items[0], _bambu, _spoolPetgGrey, 1, 30, printed: false, note: "Відшарування на третьому шарі");
            await PrintAsync(o2.Items[0], _bambu, _spoolPetgGrey, 1, 70);
            await PrintAsync(o2.Items[0], _bambu, _spoolPetgGrey, 1, 69);
            await CompleteAsync(o2.Order, null);
            await ShiftAsync(o2.Order, days: 13);

            var o3 = await AddOrderAsync(customers[2], _today.AddDays(-5), null,
                Item("Шестерня редуктора", _petgOrange, _prusa, 10, 42, 18, (60, 60, 12), labor: 3));
            await ScheduleAsync(o3.Order);
            await PrintAsync(o3.Items[0], _prusa, _spoolPetgOrange, 6, 118);
            await PrintAsync(o3.Items[0], _ender, _spoolPetgOrange, 4, 78);
            await CompleteAsync(o3.Order, null);
            await ShiftAsync(o3.Order, days: 6);

            var o4 = await AddOrderAsync(customers[3], null, null,
                Item("Підставка для телефону", _plaWhite, _ender, 1, 120, 45, (90, 80, 110)));
            await ChangeStatusAsync(o4.Order, OrderStatus.Cancelled, "Клієнт відмовився");
            await ShiftAsync(o4.Order, days: 4);

            // Printing now.
            var o5 = await AddOrderAsync(customers[1], _today.AddDays(3), "Прототипи для узгодження форми",
                Item("Прототип ручки", _plaWhite, _bambu, 3, 150, 52, (140, 40, 35), labor: 20),
                Item("Ковпачок", _plaWhite, _bambu, 3, 25, 6, (30, 30, 15)));
            await ScheduleAsync(o5.Order);
            await PrintAsync(o5.Items[0], _bambu, _spoolPlaWhite, 1, 57);
            var printing = await QueueAsync(o5.Items[0], _bambu, _spoolPlaWhite, 2);
            await QueueAsync(o5.Items[1], _bambu, _spoolPlaWhite, 3);
            await StartAsync(printing);

            var o6 = await AddOrderAsync(customers[4], _today.AddDays(6), "Для лабораторних стендів",
                Item("Тримач кабелю", _plaBlack, _prusa, 20, 18, 7, (40, 20, 15)));
            await ScheduleAsync(o6.Order);
            var holders = await QueueAsync(o6.Items[0], _prusa, _spoolPlaBlack2, 10);
            await QueueAsync(o6.Items[0], _prusa, _spoolPlaBlack2, 10);
            await StartAsync(holders);

            // Waiting in the queue; the TPU spool is nearly empty, so the queue warns about it.
            var o7 = await AddOrderAsync(customers[0], _today.AddDays(9), null,
                Item("Гнучка накладка", _tpu, _ender, 6, 60, 22, (70, 50, 8), labor: 5));
            await ScheduleAsync(o7.Order);
            await QueueAsync(o7.Items[0], _ender, _spoolTpu, 6);

            // Scheduled but not queued, and already late.
            var o8 = await AddOrderAsync(customers[2], _today.AddDays(-1), "Терміново",
                Item("Втулка", _petgGrey, _prusa, 8, 35, 11, (30, 30, 25)));
            await ScheduleAsync(o8.Order);

            await AddOrderAsync(customers[3], _today.AddDays(14), "Масштаб 1:100",
                Item("Макет будинку", _plaWhite, _bambu, 1, 900, 310, (240, 230, 160), labor: 45, extra: 80));
            await AddOrderAsync(customers[4], null, "Узгодити колір",
                Item("Заглушка", _tpu, _ender, 50, 6, 2, (15, 15, 10)));
        }

        public async Task<T> Db<T>(Func<AppDbContext, Task<T>> action)
        {
            using var scope = services.CreateScope();
            return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        private async Task<T> Use<TService, T>(Func<TService, Task<T>> action) where TService : notnull
        {
            using var scope = services.CreateScope();
            return await action(scope.ServiceProvider.GetRequiredService<TService>());
        }

        private async Task AddCatalogAsync()
        {
            await Use<PricingSettingsService, bool>(async s =>
            {
                await s.SaveAsync(new PricingSettingsInput
                {
                    ElectricityPricePerKwh = 7.5m, LaborRatePerHour = 250, WastePercent = 8,
                    FailureRiskPercent = 5, MarkupPercent = 35, MinimumOrderPrice = 150,
                });
                return true;
            });

            (_prusa, _bambu, _ender) = await Db(async db =>
            {
                Printer P(string name, string model, int watts, decimal rate, int x, int y, int z) => new()
                {
                    Name = name, Model = model, PowerWatts = watts, HourlyRate = rate,
                    BuildWidthMm = x, BuildDepthMm = y, BuildHeightMm = z, Status = PrinterStatus.Available,
                };
                var printers = new[]
                {
                    P("Принтер 1", "Prusa MK4", 120, 25, 250, 210, 220),
                    P("Принтер 2", "Bambu Lab P1S", 150, 30, 256, 256, 256),
                    P("Принтер 3", "Creality Ender-3 V3", 110, 15, 220, 220, 250),
                };
                db.Printers.AddRange(printers);

                Material M(string type, string color, decimal price, int low) => new() { Type = type, Color = color, PricePerKg = price, LowStockThresholdGrams = low };
                var materials = new[]
                {
                    M("PLA", "Чорний", 650, 500), M("PLA", "Білий", 650, 500), M("PETG", "Сірий", 750, 400),
                    M("PETG", "Помаранчевий", 750, 400), M("TPU", "Чорний", 1100, 300),
                };
                db.Materials.AddRange(materials);
                await db.SaveChangesAsync();
                (_plaBlack, _plaWhite, _petgGrey, _petgOrange, _tpu) = (materials[0].Id, materials[1].Id, materials[2].Id, materials[3].Id, materials[4].Id);
                return (printers[0].Id, printers[1].Id, printers[2].Id);
            });

            _spoolPlaBlack = await ReceiveAsync(_plaBlack, 1000, 40);
            _spoolPlaBlack2 = await ReceiveAsync(_plaBlack, 1000, 3);
            _spoolPlaWhite = await ReceiveAsync(_plaWhite, 1000, 15);
            _spoolPetgGrey = await ReceiveAsync(_petgGrey, 1000, 30);
            _spoolPetgOrange = await ReceiveAsync(_petgOrange, 1000, 30);
            _spoolTpu = await ReceiveAsync(_tpu, 120, 60);
        }

        private Task<int> ReceiveAsync(int materialId, decimal grams, int daysAgo) =>
            Use<InventoryService, int>(async s => (await s.ReceiveAsync(new ReceiveSpoolInput
            {
                MaterialId = materialId, Grams = grams, ReceivedOn = _today.AddDays(-daysAgo), Note = "Демонстраційні дані",
            }))!.Id);

        private Task<List<int>> AddCustomersAsync() => Db(async db =>
        {
            var created = DateTime.UtcNow;
            var customers = new[]
            {
                new Customer { FullName = "Олена Коваленко", Phone = "+380 67 000 00 01", CreatedAtUtc = created },
                new Customer { FullName = "ТОВ «Сенсор-Лаб» (вигадана)", Email = "orders@example.com", CreatedAtUtc = created },
                new Customer { FullName = "Андрій Мельник", Phone = "+380 50 000 00 02", CreatedAtUtc = created },
                new Customer { FullName = "Ірина Бондар", CreatedAtUtc = created, Notes = "Забирає замовлення сама" },
                new Customer { FullName = "Навчальна лабораторія (приклад)", Email = "lab@example.com", CreatedAtUtc = created },
            };
            db.Customers.AddRange(customers);
            await db.SaveChangesAsync();
            return customers.Select(c => c.Id).ToList();
        });

        private static OrderItemInput Item(string name, int material, int printer, int quantity, int minutes, decimal grams,
            (decimal X, decimal Y, decimal Z) size, int labor = 0, decimal extra = 0) => new()
        {
            Name = name, MaterialId = material, PrinterId = printer, Quantity = quantity,
            PrintHours = minutes / 60, PrintMinutes = minutes % 60, WeightGrams = grams,
            LaborMinutes = labor, ExtraCost = extra, SizeXMm = size.X, SizeYMm = size.Y, SizeZMm = size.Z,
        };

        private async Task<(int Order, List<int> Items)> AddOrderAsync(int customerId, DateOnly? due, string? notes, params OrderItemInput[] items)
        {
            var orderId = (await Use<OrderService, Order?>(s => s.CreateAsync(new OrderInput { CustomerId = customerId, DueDate = due, Notes = notes })))!.Id;
            foreach (var item in items)
            {
                Check(await Use<OrderService, OrderResult>(s => s.SaveItemAsync(orderId, null, item)));
            }

            var ids = await Db(db => db.OrderItems.Where(i => i.OrderId == orderId).OrderBy(i => i.Id).Select(i => i.Id).ToListAsync());
            return (orderId, ids);
        }

        private Task ScheduleAsync(int orderId) => ChangeStatusAsync(orderId, OrderStatus.Scheduled, null);

        private Task CompleteAsync(int orderId, string? note) => ChangeStatusAsync(orderId, OrderStatus.Completed, note);

        private async Task ChangeStatusAsync(int orderId, OrderStatus to, string? note) =>
            Check(await Use<OrderService, OrderResult>(s => s.ChangeStatusAsync(orderId, to, note)));

        private async Task<int> QueueAsync(int itemId, int printerId, int spoolId, int quantity)
        {
            Check(await Use<PrintJobService, QueueResult>(s => s.CreateAsync(itemId, new PrintJobInput { PrinterId = printerId, SpoolId = spoolId, Quantity = quantity })));
            return await Db(db => db.PrintJobs.MaxAsync(j => j.Id));
        }

        private async Task StartAsync(int jobId) => Check(await Use<PrintJobService, QueueResult>(s => s.StartAsync(jobId)));

        private async Task PrintAsync(int itemId, int printerId, int spoolId, int quantity, decimal grams, bool printed = true, string? note = null)
        {
            var jobId = await QueueAsync(itemId, printerId, spoolId, quantity);
            await StartAsync(jobId);
            Check(await Use<PrintJobService, QueueResult>(s => s.FinishAsync(jobId, printed, new FinishJobInput { UsedGrams = grams, Note = note, Requeue = false })));
        }

        /// <summary>Moves every timestamp of an order, its jobs and their write-offs back in time.</summary>
        private Task ShiftAsync(int orderId, int days) => Db(async db =>
        {
            var back = TimeSpan.FromDays(days);
            var order = await db.Orders
                .Include(o => o.StatusHistory)
                .Include(o => o.Items).ThenInclude(i => i.PrintJobs)
                .SingleAsync(o => o.Id == orderId);
            order.CreatedAtUtc -= back;
            foreach (var change in order.StatusHistory)
            {
                change.ChangedAtUtc -= back;
            }

            var jobs = order.Items.SelectMany(i => i.PrintJobs).ToList();
            foreach (var item in order.Items.Where(i => i.Cost is not null))
            {
                item.Cost!.CalculatedAtUtc -= back;
            }

            foreach (var job in jobs)
            {
                job.CreatedAtUtc -= back;
                job.StartedAtUtc -= back;
                job.FinishedAtUtc -= back;

                // Make the recorded print time match the estimate instead of a few milliseconds.
                if (job.StartedAtUtc is { } started && job.FinishedAtUtc is not null)
                {
                    var minutes = await db.OrderItems.Where(i => i.Id == job.OrderItemId).Select(i => i.PrintMinutesPerUnit).SingleAsync() * job.Quantity;
                    job.StartedAtUtc = job.FinishedAtUtc.Value.AddMinutes(-(job.Status == PrintJobStatus.Failed ? minutes / 4 : minutes));
                }

                var prefix = $"Завдання друку №{job.Id}:";
                foreach (var entry in await db.StockTransactions.Where(t => t.Note!.StartsWith(prefix)).ToListAsync())
                {
                    entry.CreatedAtUtc -= back;
                }
            }

            await db.SaveChangesAsync();
            return true;
        });

        private static void Check<T>(T result) where T : struct, Enum
        {
            if (!EqualityComparer<T>.Default.Equals(result, default))
            {
                throw new InvalidOperationException($"Demo data step failed: {result}");
            }
        }
    }
}
