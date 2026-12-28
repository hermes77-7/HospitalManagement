using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Integration;

public sealed class LocalBillingGateway : IBillingGateway
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<LocalBillingGateway> _logger;

    public LocalBillingGateway(ApplicationDbContext db, ILogger<LocalBillingGateway> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<BillingResult> EnsureInvoiceAsync(
        ConsultationInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = await FindTrackedAsync(request.ConsultationId, cancellationToken);
        if (existing is not null)
        {
            _logger.LogInformation(
                "Invoice {InvoiceId} already exists for consultation {ConsultationId}.",
                existing.Id,
                request.ConsultationId);
            return ToResult(existing, createdNow: false);
        }

        var lines = request.Lines.ToList();
        var invoice = new IntegrationInvoice
        {
            ConsultationId = request.ConsultationId,
            PatientUserId = request.PatientUserId,
            PatientName = request.PatientName,
            Total = lines.Sum(line => line.LineTotal),
            CreatedAt = DateTime.UtcNow,
            Lines = lines.Select(line => new IntegrationInvoiceLine
            {
                Description = line.Description,
                UnitPrice = line.UnitPrice,
                Quantity = line.Quantity
            }).ToList()
        };

        _db.IntegrationInvoices.Add(invoice);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Invoice insert conflict for consultation {ConsultationId}.", request.ConsultationId);
            var winner = await _db.IntegrationInvoices
                .AsNoTracking()
                .Include(row => row.Lines)
                .FirstOrDefaultAsync(row => row.ConsultationId == request.ConsultationId, cancellationToken);
            if (winner is null)
                throw;

            return ToResult(winner, createdNow: false);
        }

        _logger.LogInformation(
            "Created invoice {InvoiceId} for consultation {ConsultationId}.",
            invoice.Id,
            request.ConsultationId);
        return ToResult(invoice, createdNow: true);
    }

    public async Task<BillingResult?> FindInvoiceAsync(int consultationId, CancellationToken cancellationToken = default)
    {
        var invoice = await _db.IntegrationInvoices
            .AsNoTracking()
            .Include(row => row.Lines)
            .FirstOrDefaultAsync(row => row.ConsultationId == consultationId, cancellationToken);

        return invoice is null ? null : ToResult(invoice, createdNow: false);
    }

    private Task<IntegrationInvoice?> FindTrackedAsync(int consultationId, CancellationToken cancellationToken) =>
        _db.IntegrationInvoices
            .Include(row => row.Lines)
            .FirstOrDefaultAsync(row => row.ConsultationId == consultationId, cancellationToken);

    private static BillingResult ToResult(IntegrationInvoice invoice, bool createdNow) =>
        new(
            invoice.Id,
            invoice.Total,
            createdNow,
            invoice.Lines
                .OrderBy(line => line.Id)
                .Select(line => new InvoiceLine(line.Description, line.UnitPrice, line.Quantity))
                .ToList());
}
