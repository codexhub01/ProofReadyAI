
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProofReadyAI.API.Data;
using ProofReadyAI.API.DTOs;
using ProofReadyAI.API.Models;

namespace ProofReadyAI.API.Controllers;

[ApiController]
[Route("api/cases")]
public class CasesController : ControllerBase
{
    private readonly AppDbContext _context;

    public CasesController(AppDbContext context)
    {
        _context = context;
    }


    [HttpGet]
    public async Task<IActionResult> GetAllCases()
    {
        var cases = await _context.TransactionCases
     .AsNoTracking()
     .Where(c => !c.IsArchived)
     .OrderByDescending(c => c.CreatedAt)
     .ToListAsync();
        return Ok(cases);
    }


    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCaseById(Guid id)
    {
        var existingCase = await _context.TransactionCases
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (existingCase == null)
        {
            return NotFound(new
            {
                Message = "Case not found."
            });
        }

        return Ok(existingCase);
    }


    [HttpPost]
    public async Task<IActionResult> CreateCase(
        [FromBody] CreateCaseRequest request)
    {
        var newCase = new TransactionCase
        {
            CaseNumber = $"PR-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            SupplierName = request.SupplierName.Trim(),
            BuyerName = request.BuyerName.Trim(),
            PurchaseOrderAmount = request.PurchaseOrderAmount,
            InvoiceAmount = request.InvoiceAmount,
            AmountReceived = request.AmountReceived,
            Status = "Created",
            CreatedAt = DateTime.UtcNow
        };

        _context.TransactionCases.Add(newCase);

        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetCaseById),
            new { id = newCase.Id },
            newCase);
    }


    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCase(
        Guid id,
        [FromBody] UpdateCaseRequest request)
    {
        var existingCase = await _context.TransactionCases
            .FirstOrDefaultAsync(c => c.Id == id);

        if (existingCase == null)
        {
            return NotFound(new
            {
                Message = "Case not found."
            });
        }

        existingCase.SupplierName = request.SupplierName.Trim();
        existingCase.BuyerName = request.BuyerName.Trim();
        existingCase.PurchaseOrderAmount = request.PurchaseOrderAmount;
        existingCase.InvoiceAmount = request.InvoiceAmount;
        existingCase.AmountReceived = request.AmountReceived;
        if (!CaseStatuses.All.Contains(
        request.Status.Trim(),
        StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                Message = "Invalid case status.",
                AllowedStatuses = CaseStatuses.All
            });
        }

        existingCase.Status = CaseStatuses.All.First(
            status => status.Equals(
                request.Status.Trim(),
                StringComparison.OrdinalIgnoreCase));

        await _context.SaveChangesAsync();

        return Ok(existingCase);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> ArchiveCase(Guid id)
    {
        var existingCase = await _context.TransactionCases
            .FirstOrDefaultAsync(c => c.Id == id);

        if (existingCase == null)
        {
            return NotFound(new
            {
                Message = "Case not found."
            });
        }

        if (existingCase.IsArchived)
        {
            return BadRequest(new
            {
                Message = "Case is already archived."
            });
        }

        existingCase.IsArchived = true;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            Message = "Case archived successfully.",
            CaseId = existingCase.Id,
            CaseNumber = existingCase.CaseNumber,
            IsArchived = existingCase.IsArchived
        });
    }


    [HttpGet("archived")]
    public async Task<IActionResult> GetArchivedCases()
    {
        var archivedCases = await _context.TransactionCases
            .AsNoTracking()
            .Where(c => c.IsArchived)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return Ok(archivedCases);
    }


    [HttpPut("{id:guid}/restore")]
    public async Task<IActionResult> RestoreCase(Guid id)
    {
        var existingCase = await _context.TransactionCases
            .FirstOrDefaultAsync(c => c.Id == id);

        if (existingCase == null)
        {
            return NotFound(new
            {
                Message = "Case not found."
            });
        }

        if (!existingCase.IsArchived)
        {
            return BadRequest(new
            {
                Message = "Case is not archived."
            });
        }

        existingCase.IsArchived = false;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            Message = "Case restored successfully.",
            Case = existingCase
        });
    }


}
