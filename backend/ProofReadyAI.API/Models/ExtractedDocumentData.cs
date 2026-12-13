
namespace ProofReadyAI.API.Models;

public class ExtractedDocumentData
{
    public string DocumentType { get; set; } = string.Empty;

    public string? DocumentNumber { get; set; }

    public string? PurchaseOrderNumber { get; set; }

    public string? SupplierName { get; set; }

    public string? BuyerName { get; set; }

    public DateTime? DocumentDate { get; set; }

    public DateTime? DueDate { get; set; }

    public decimal? OrderAmount { get; set; }

    public decimal? InvoiceAmount { get; set; }

    public decimal? PaymentAmount { get; set; }

    public decimal? PromisedPaymentAmount { get; set; }

    public decimal? DisputedAmount { get; set; }
}
