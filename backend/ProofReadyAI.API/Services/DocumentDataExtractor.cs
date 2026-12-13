
using System.Text.RegularExpressions;
using ProofReadyAI.API.Models;

namespace ProofReadyAI.API.Services;

public class DocumentDataExtractor
{
    public ExtractedDocumentData ExtractPurchaseOrder(string text)
    {
        var result = new ExtractedDocumentData
        {
            DocumentType = "PurchaseOrder"
        };

        result.PurchaseOrderNumber =
            Match(text, @"PO[- ]\d{4}[- ]\d+");

        result.BuyerName = ExtractCompanyName(
    text, "BUYER", "SUPPLIER");

        result.SupplierName = ExtractCompanyName(
            text, "SUPPLIER", "ORDER DETAILS");

        var orderAmount =
            Match(text, @"ORDER TOTAL\s*Rs\.?\s*([\d,]+\.?\d*)");

        if (decimal.TryParse(
            orderAmount?.Replace(",", ""),
            out var amount))
        {
            result.OrderAmount = amount;
        }

        return result;
    }

    private static string? Match(string text, string pattern)
    {
        var match = Regex.Match(
            text,
            pattern,
            RegexOptions.IgnoreCase |
            RegexOptions.Singleline);

        return match.Success
            ? match.Groups[1].Success
                ? match.Groups[1].Value.Trim()
                : match.Value.Trim()
            : null;
    }

    private static string? ExtractCompanyName(
    string text,
    string startLabel,
    string endLabel)
    {
        var pattern =
            $@"{Regex.Escape(startLabel)}\s*(.+?)\s*" +
            $@"(?={Regex.Escape(endLabel)})";

        var match = Regex.Match(
            text,
            pattern,
            RegexOptions.IgnoreCase |
            RegexOptions.Singleline);

        if (!match.Success)
            return null;

        var section = match.Groups[1].Value.Trim();

        return section
            .Split(new[] { "Email:", "Email" },
                StringSplitOptions.None)[0]
            .Split(new[] { "Plot ", "Unit " },
                StringSplitOptions.None)[0]
            .Trim();
    }


    public ExtractedDocumentData ExtractInvoice(string text)
    {
        var result = new ExtractedDocumentData
        {
            DocumentType = "Invoice"
        };

        result.DocumentNumber =
    Match(text, @"INVOICE\s*(?:NUMBER|NO\.?|#)?\s*[|:\-]?\s*(INV[- ]\d{4}[- ]\d+)");

        result.PurchaseOrderNumber =
            Match(text, @"PO[- ]\d{4}[- ]\d+");

        result.SupplierName =
            ExtractCompanyName(text, "SUPPLIER", "INVOICE");

        result.BuyerName =
            ExtractCompanyName(text, "BUYER", "INVOICE");

        var invoiceDate =
            Match(text, @"INVOICE\s*DATE\s*:?\s*(\d{1,2}\s+[A-Z]{3}\s+\d{4})");

        if (DateTime.TryParse(invoiceDate, out var parsedInvoiceDate))
            result.DocumentDate = parsedInvoiceDate;

        var dueDate =
            Match(text, @"DUE\s*DATE\s*:?\s*(\d{1,2}\s+[A-Z]{3}\s+\d{4})");

        if (DateTime.TryParse(dueDate, out var parsedDueDate))
            result.DueDate = parsedDueDate;

        var invoiceAmount =
            Match(text, @"INVOICE\s*TOTAL\s*Rs\.?\s*([\d,]+\.?\d*)");

        if (decimal.TryParse(
            invoiceAmount?.Replace(",", ""),
            out var amount))
        {
            result.InvoiceAmount = amount;
        }

        var paymentAmount =
            Match(text, @"PAYMENT\s*RECEIVED\s*Rs\.?\s*([\d,]+\.?\d*)");

        if (decimal.TryParse(
            paymentAmount?.Replace(",", ""),
            out var paidAmount))
        {
            result.PaymentAmount = paidAmount;
        }

        return result;
    }


    public ExtractedDocumentData ExtractPaymentReceipt(string text)
    {
        var result = new ExtractedDocumentData
        {
            DocumentType = "PaymentReceipt"
        };

        result.DocumentNumber =
            Match(text, @"(?:RECEIPT\s*(?:NUMBER|NO\.?)?\s*[|:]?\s*)(PR-\d{4}-\d+)");

        result.PurchaseOrderNumber =
            Match(text, @"PO[- ]\d{4}[- ]\d+");

        result.SupplierName =
    Match(text, @"Received\s*by\s*(.+?)(?=Against\s*invoice)");

        result.BuyerName =
            Match(text, @"Received\s*from\s*(.+?)(?=Received\s*by|Against\s*invoice)");

        // Extract receipt date
        var paymentDate =
            Match(text, @"RECEIPT\s*DATE\s*:?\s*(\d{1,2}\s+[A-Z]{3}\s+\d{4})");

        if (DateTime.TryParse(paymentDate, out var parsedDate))
            result.DocumentDate = parsedDate;

        // Extract received amount
        var paymentAmount =
            Match(text, @"Amount\s*received\s*Rs\.?\s*([\d,]+\.?\d*)");

        if (decimal.TryParse(
            paymentAmount?.Replace(",", ""),
            out var amount))
        {
            result.PaymentAmount = amount;
        }

        return result;
    }


}
