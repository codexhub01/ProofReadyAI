
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProofReadyAI.API.Data;
using ProofReadyAI.API.Models;
using System.Security;
using ProofReadyAI.API.Services;

namespace ProofReadyAI.API.Controllers;

[ApiController]
[Route("api/cases/{caseId:guid}/documents")]
public class DocumentsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly PdfTextExtractor _pdfTextExtractor;
    private readonly DocumentDataExtractor _documentDataExtractor;

    public DocumentsController(
    AppDbContext context,
    IWebHostEnvironment environment,
    PdfTextExtractor pdfTextExtractor,
    DocumentDataExtractor documentDataExtractor)
    {
        _context = context;
        _environment = environment;
        _pdfTextExtractor = pdfTextExtractor;
        _documentDataExtractor = documentDataExtractor;
    }


    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadDocument(
        Guid caseId,
        [FromForm] IFormFile file,
        [FromForm] string documentType)
    {
        // 1. Validate file
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { Message = "Please select a file." });
        }

        const long maxFileSize = 10 * 1024 * 1024;

        if (file.Length > maxFileSize)
        {
            return BadRequest(new
            {
                Message = "File size cannot exceed 10 MB."
            });
        }

        // 2. Validate document type
        var allowedDocumentTypes = new[]
        {
        "PurchaseOrder",
        "Invoice",
        "PaymentReceipt",
        "DeliveryProof",
        "BuyerCorrespondence",
        "Other"
    };

        if (string.IsNullOrWhiteSpace(documentType) ||
            !allowedDocumentTypes.Contains(documentType))
        {
            return BadRequest(new
            {
                Message = "Invalid document type."
            });
        }

        // 3. Check whether the case exists and is active
        var existingCase = await _context.TransactionCases
            .FirstOrDefaultAsync(c =>
                c.Id == caseId && !c.IsArchived);

        if (existingCase == null)
        {
            return NotFound(new
            {
                Message = "Active case not found."
            });
        }

        // 4. Validate file extension and MIME type
        var extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        var allowedFiles = new Dictionary<string, string>
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

        if (!allowedFiles.TryGetValue(extension, out var expectedMime) ||
            !string.Equals(file.ContentType, expectedMime,
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                Message = "Only PDF, JPG and PNG files are allowed."
            });
        }

        // 5. Validate actual file signature
        var signature = new byte[8];

        await using (var stream = file.OpenReadStream())
        {
            var bytesRead = await stream.ReadAsync(signature.AsMemory());

            bool validSignature = extension switch
            {
                ".pdf" => bytesRead >= 5 &&
                    signature[0] == 0x25 &&
                    signature[1] == 0x50 &&
                    signature[2] == 0x44 &&
                    signature[3] == 0x46 &&
                    signature[4] == 0x2D,

                ".jpg" or ".jpeg" => bytesRead >= 3 &&
                    signature[0] == 0xFF &&
                    signature[1] == 0xD8 &&
                    signature[2] == 0xFF,

                ".png" => bytesRead >= 8 &&
                    signature.SequenceEqual(
                        new byte[] { 0x89, 0x50, 0x4E, 0x47,
                                 0x0D, 0x0A, 0x1A, 0x0A }),

                _ => false
            };

            if (!validSignature)
            {
                return BadRequest(new
                {
                    Message = "The file content does not match its extension."
                });
            }
        }

        // 6. Create secure storage location
        var storageFolder = Path.Combine(
            _environment.ContentRootPath,
            "App_Data",
            "CaseDocuments");

        Directory.CreateDirectory(storageFolder);

        var storedFileName = $"{Guid.NewGuid():N}{extension}";

        var fullPath = Path.Combine(storageFolder, storedFileName);

        var relativePath = Path.Combine(
            "App_Data",
            "CaseDocuments",
            storedFileName);

        // 7. Save file and database metadata
        try
        {
            await using (var fileStream = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true))
            {
                await file.CopyToAsync(fileStream);
            }

            var document = new Document
            {
                TransactionCaseId = caseId,
                DocumentType = documentType,
                OriginalFileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                ContentType = expectedMime,
                FileSize = file.Length,
                StoragePath = relativePath,
                UploadedAt = DateTime.UtcNow
            };

            _context.Documents.Add(document);

            await _context.SaveChangesAsync();

            return Created(
                $"/api/cases/{caseId}/documents/{document.Id}",
                new
                {
                    document.Id,
                    document.TransactionCaseId,
                    document.DocumentType,
                    document.OriginalFileName,
                    document.ContentType,
                    document.FileSize,
                    document.UploadedAt
                });
        }
        catch
        {
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }

            throw;
        }
    }



    [HttpGet]
    public async Task<IActionResult> GetDocuments(Guid caseId)
    {
        // Check whether the case exists.
        // Archived cases are included so their history remains accessible.
        var existingCase = await _context.TransactionCases
            .AsNoTracking()
            .AnyAsync(c => c.Id == caseId);

        if (!existingCase)
        {
            return NotFound(new
            {
                Message = "Case not found."
            });
        }

        // Retrieve documents linked to this case.
        var documents = await _context.Documents
            .AsNoTracking()
            .Where(d => d.TransactionCaseId == caseId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new
            {
                d.Id,
                d.TransactionCaseId,
                d.DocumentType,
                d.OriginalFileName,
                d.ContentType,
                d.FileSize,
                d.UploadedAt
            })
            .ToListAsync();

        return Ok(documents);
    }


    [HttpGet("{documentId:guid}")]
    public async Task<IActionResult> DownloadDocument(
        Guid caseId,
        Guid documentId)
    {
        // 1. Find the document linked to this case
        var document = await _context.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(d =>
                d.Id == documentId &&
                d.TransactionCaseId == caseId);

        if (document == null)
        {
            return NotFound(new
            {
                Message = "Document not found."
            });
        }

        // 2. Resolve the secure storage directory
        var storageRoot = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                "App_Data",
                "CaseDocuments"))
            + Path.DirectorySeparatorChar;

        var fullPath = Path.GetFullPath(
            Path.Combine(
                _environment.ContentRootPath,
                document.StoragePath));

        // 3. Prevent access outside the document storage directory
        if (!fullPath.StartsWith(
            storageRoot,
            StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                Message = "Invalid document storage path."
            });
        }

        // 4. Check whether the physical file exists
        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new
            {
                Message = "Document file not found in storage."
            });
        }

        // 5. Return the original file
        return PhysicalFile(
            fullPath,
            document.ContentType,
            document.OriginalFileName);
    }

    [HttpGet("{documentId:guid}/text")]
    public async Task<IActionResult> ExtractDocumentText(
    Guid caseId,
    Guid documentId)
    {
        var document = await _context.Documents
            .FirstOrDefaultAsync(d =>
                d.Id == documentId &&
                d.TransactionCaseId == caseId);

        if (document == null)
        {
            return NotFound(new
            {
                Message = "Document not found."
            });
        }

        if (document.ContentType != "application/pdf")
        {
            return BadRequest(new
            {
                Message = "Text extraction currently supports PDF files only."
            });
        }

        var fullPath = Path.Combine(
            _environment.ContentRootPath,
            document.StoragePath);

        if (!System.IO.File.Exists(fullPath))
        {
            return NotFound(new
            {
                Message = "Stored file not found."
            });
        }

        var extractedText = _pdfTextExtractor.ExtractText(fullPath);


        ExtractedDocumentData? structuredData = document.DocumentType switch
        {
            "PurchaseOrder" =>
                _documentDataExtractor.ExtractPurchaseOrder(extractedText),

            "Invoice" =>
                _documentDataExtractor.ExtractInvoice(extractedText),

            "PaymentReceipt" =>
                _documentDataExtractor.ExtractPaymentReceipt(extractedText),

            _ => null
        };


        return Ok(new
        {
            document.Id,
            document.OriginalFileName,
            ExtractedText = extractedText,
            StructuredData = structuredData
        });
    }


}
