namespace Designs.Core;

/// <summary>Feedback on a design, or on one of its files. Kept apart from the design so a reviewer can add one without editing it.</summary>
public sealed class ReviewComment
{
    public const int MaxLength = 4000;

    public int Id { get; set; }
    public int DesignId { get; set; }
    /// <summary>The file it is about; null for the whole project.</summary>
    public int? FileId { get; set; }
    /// <summary>The file's name and version when it was written, so it still reads right after the file changes.</summary>
    public string FileName { get; set; } = "";
    public string Author { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime WhenUtc { get; set; } = DateTime.UtcNow;
    /// <summary>The owner has dealt with it.</summary>
    public bool Done { get; set; }
}

public interface ICommentStore
{
    /// <summary>All comments on a design, oldest first.</summary>
    Task<List<ReviewComment>> ListAsync(int designId, CancellationToken ct = default);
    Task<int> AddAsync(ReviewComment comment, CancellationToken ct = default);
    Task SetDoneAsync(int id, bool done, CancellationToken ct = default);
}
