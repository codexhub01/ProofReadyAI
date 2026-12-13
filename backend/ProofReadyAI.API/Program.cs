
using Microsoft.EntityFrameworkCore;
using ProofReadyAI.API.Data;
using ProofReadyAI.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<PdfTextExtractor>();
builder.Services.AddScoped<DocumentDataExtractor>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// CORS configuration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("AngularFrontend");

app.MapGet("/", () => new
{
    Application = "ProofReady AI",
    Description = "Evidence Readiness API for MSMEs",
    Version = "1.0.0",
    Status = "Running"
});

app.MapGet("/api/health", () => new
{
    Status = "Healthy",
    Application = "ProofReady AI",
    Timestamp = DateTime.UtcNow
});

app.MapControllers();

app.Run();
