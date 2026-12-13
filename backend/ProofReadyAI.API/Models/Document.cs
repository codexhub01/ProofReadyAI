
namespace ProofReadyAI.API.Models;

public class Document
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TransactionCaseId { get; set; }

    public string DocumentType { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSize { get; set; }

    public string StoragePath { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public TransactionCase TransactionCase { get; set; } = null!;
}
