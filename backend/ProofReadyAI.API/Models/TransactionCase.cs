
namespace ProofReadyAI.API.Models;

public class TransactionCase
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string CaseNumber { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public string BuyerName { get; set; } = string.Empty;

    public decimal PurchaseOrderAmount { get; set; }

    public decimal InvoiceAmount { get; set; }

    public decimal AmountReceived { get; set; }

    public string Status { get; set; } = "Created";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsArchived { get; set; } = false;

    public ICollection<Document> Documents { get; set; }
        = new List<Document>();

}
