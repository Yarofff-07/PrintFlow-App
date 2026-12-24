using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Files;
using PrintFlow.Services.Orders;

namespace PrintFlow.Tests;

public sealed class ModelFileServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestFileStorage _files = new(maxSizeBytes: 10_000);

    public void Dispose()
    {
        _database.Dispose();
        _files.Dispose();
    }

    [Fact]
    public async Task Upload_stores_the_file_and_records_it()
    {
        var (orderId, itemId) = await CreateItemAsync();

        Assert.Equal(FileResult.Done, await UploadAsync(orderId, itemId, StlSamples.Binary(4), @"C:\models\bracket.STL"));

        var file = (await FindItemAsync(orderId, itemId)).ModelFile!;
        Assert.Equal("bracket.STL", file.OriginalFileName);
        Assert.Equal(84 + 50 * 4, file.SizeBytes);
        Assert.Equal([file.StoredFileName], _files.StoredFiles());

        var download = await Run(s => s.FindDownloadAsync(orderId, itemId));
        Assert.Equal(StlSamples.Binary(4), await File.ReadAllBytesAsync(download!.Value.Path));
    }

    [Fact]
    public async Task New_upload_replaces_the_old_file()
    {
        var (orderId, itemId) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "first.stl");
        var first = (await FindItemAsync(orderId, itemId)).ModelFile!;

        Assert.Equal(FileResult.Done, await UploadAsync(orderId, itemId, StlSamples.Ascii(), "second.stl"));

        var second = (await FindItemAsync(orderId, itemId)).ModelFile!;
        Assert.Equal(first.Id, second.Id);
        Assert.Equal("second.stl", second.OriginalFileName);
        Assert.Equal([second.StoredFileName], _files.StoredFiles());
    }

    [Theory]
    [InlineData("model.obj", FileResult.WrongExtension)]
    [InlineData("model", FileResult.WrongExtension)]
    [InlineData("renamed.stl", FileResult.NotStl)]
    public async Task Rejected_upload_leaves_nothing_behind(string fileName, FileResult expected)
    {
        var (orderId, itemId) = await CreateItemAsync();

        Assert.Equal(expected, await UploadAsync(orderId, itemId, "%PDF-1.7 fake"u8.ToArray(), fileName));

        Assert.Null((await FindItemAsync(orderId, itemId)).ModelFile);
        Assert.Empty(_files.StoredFiles());
    }

    [Fact]
    public async Task File_over_the_limit_is_rejected()
    {
        var (orderId, itemId) = await CreateItemAsync();

        Assert.Equal(FileResult.TooLarge, await UploadAsync(orderId, itemId, StlSamples.Binary(500), "big.stl"));
        Assert.Equal(FileResult.Missing, await UploadAsync(orderId, itemId, [], "empty.stl"));
        Assert.Equal(FileResult.NoTriangles, await UploadAsync(orderId, itemId, StlSamples.Binary(0), "empty.stl"));

        Assert.Empty(_files.StoredFiles());
    }

    [Fact]
    public async Task Rejected_replacement_keeps_the_old_file()
    {
        var (orderId, itemId) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "good.stl");

        Assert.Equal(FileResult.NotStl, await UploadAsync(orderId, itemId, "junk"u8.ToArray(), "bad.stl"));

        var file = (await FindItemAsync(orderId, itemId)).ModelFile!;
        Assert.Equal("good.stl", file.OriginalFileName);
        Assert.Equal([file.StoredFileName], _files.StoredFiles());
    }

    [Fact]
    public async Task Delete_removes_record_and_file()
    {
        var (orderId, itemId) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "part.stl");

        Assert.Equal(FileResult.Done, await Run(s => s.DeleteAsync(orderId, itemId)));

        Assert.Null((await FindItemAsync(orderId, itemId)).ModelFile);
        Assert.Empty(_files.StoredFiles());
        Assert.Equal(FileResult.NotFound, await Run(s => s.DeleteAsync(orderId, itemId)));
        Assert.Null(await Run(s => s.FindDownloadAsync(orderId, itemId)));
    }

    [Fact]
    public async Task Files_are_locked_once_printing_starts_but_still_downloadable()
    {
        var (orderId, itemId) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "part.stl");
        await RunOrders(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null));
        await RunOrders(s => s.ChangeStatusAsync(orderId, OrderStatus.InProgress, null));

        Assert.Equal(FileResult.Locked, await UploadAsync(orderId, itemId, StlSamples.Binary(2), "new.stl"));
        Assert.Equal(FileResult.Locked, await Run(s => s.DeleteAsync(orderId, itemId)));

        Assert.Equal("part.stl", (await FindItemAsync(orderId, itemId)).ModelFile!.OriginalFileName);
        Assert.Single(_files.StoredFiles());
        Assert.NotNull(await Run(s => s.FindDownloadAsync(orderId, itemId)));
    }

    [Fact]
    public async Task Item_from_another_order_is_not_found()
    {
        var (orderId, itemId) = await CreateItemAsync();
        var (otherOrderId, _) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "part.stl");

        Assert.Equal(FileResult.NotFound, await UploadAsync(otherOrderId, itemId, StlSamples.Binary(1), "x.stl"));
        Assert.Equal(FileResult.NotFound, await Run(s => s.DeleteAsync(otherOrderId, itemId)));
        Assert.Null(await Run(s => s.FindDownloadAsync(otherOrderId, itemId)));
        Assert.Null(await Run(s => s.FindItemAsync(otherOrderId, itemId)));
    }

    [Fact]
    public async Task Deleting_the_item_deletes_its_file()
    {
        var (orderId, itemId) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "part.stl");

        Assert.Equal(OrderResult.Done, await RunOrders(s => s.DeleteItemAsync(orderId, itemId)));

        Assert.Empty(_files.StoredFiles());
        await using var db = _database.CreateContext();
        Assert.Empty(db.ModelFiles);
    }

    [Fact]
    public async Task Order_details_list_items_with_their_files()
    {
        var (orderId, itemId) = await CreateItemAsync();
        await UploadAsync(orderId, itemId, StlSamples.Binary(1), "part.stl");

        var order = (await RunOrders(s => s.FindAsync(orderId)))!;
        Assert.Equal("part.stl", Assert.Single(order.Items).ModelFile!.OriginalFileName);
    }

    private async Task<FileResult> UploadAsync(int orderId, int itemId, byte[] content, string fileName)
    {
        using var stream = new MemoryStream(content);
        return await Run(s => s.UploadAsync(orderId, itemId, stream, fileName));
    }

    private async Task<OrderItem> FindItemAsync(int orderId, int itemId) =>
        (await Run(s => s.FindItemAsync(orderId, itemId)))!;

    private async Task<T> Run<T>(Func<ModelFileService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new ModelFileService(db, _files.Storage));
    }

    private async Task<T> RunOrders<T>(Func<OrderService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new OrderService(db, _files.Storage));
    }

    private async Task<(int OrderId, int ItemId)> CreateItemAsync()
    {
        await using var db = _database.CreateContext();
        var item = new OrderItem
        {
            Name = "Bracket",
            Quantity = 1,
            PrintMinutesPerUnit = 30,
            WeightGramsPerUnit = 10,
            Material = new Material { Type = "PLA", Color = $"Color {Guid.NewGuid()}" },
            Printer = new Printer { Name = $"Printer {Guid.NewGuid()}", Model = "Test", PowerWatts = 200, HourlyRate = 10 },
        };
        var order = new Order
        {
            Customer = new Customer { FullName = "Test customer", CreatedAtUtc = DateTime.UtcNow },
            Status = OrderStatus.New,
            CreatedAtUtc = DateTime.UtcNow,
            Items = [item],
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return (order.Id, item.Id);
    }
}
