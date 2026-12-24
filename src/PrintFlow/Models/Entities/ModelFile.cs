namespace PrintFlow.Models.Entities;

/// <summary>The STL model of an order item. The file itself lives in the models folder next to the database.</summary>
public class ModelFile
{
    public int Id { get; set; }
    public int OrderItemId { get; set; }
    public OrderItem OrderItem { get; set; } = null!;

    /// <summary>The name the file had on the uploader's computer. Shown and used for downloads only.</summary>
    public string OriginalFileName { get; set; } = "";

    /// <summary>The generated name on disk, so user input never becomes part of a path.</summary>
    public string StoredFileName { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
}
