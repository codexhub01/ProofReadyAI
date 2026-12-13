
using System.ComponentModel.DataAnnotations;

namespace ProofReadyAI.API.DTOs;

public class UpdateCaseRequest : IValidatableObject
{
    [Required]
    [MaxLength(150)]
    public string SupplierName { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string BuyerName { get; set; } = string.Empty;

    [Range(0.01, 999999999)]
    public decimal PurchaseOrderAmount { get; set; }

    [Range(0.01, 999999999)]
    public decimal InvoiceAmount { get; set; }

    [Range(0, 999999999)]
    public decimal AmountReceived { get; set; }

    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Created";

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (AmountReceived > InvoiceAmount)
        {
            yield return new ValidationResult(
                "Amount received cannot exceed invoice amount.",
                new[] { nameof(AmountReceived) });
        }
    }
}
