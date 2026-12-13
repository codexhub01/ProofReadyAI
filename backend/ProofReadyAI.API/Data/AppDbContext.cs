
using Microsoft.EntityFrameworkCore;
using ProofReadyAI.API.Models;

namespace ProofReadyAI.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<TransactionCase> TransactionCases => Set<TransactionCase>();

    public DbSet<Document> Documents => Set<Document>();

}
