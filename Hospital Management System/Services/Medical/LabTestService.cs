using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Medical;

public interface ILabTestService
{
    Task<int> RequestAsync(
        int consultationId,
        ClinicalActor actor,
        LabRequestDraft draft,
        CancellationToken cancellationToken = default);

    Task RecordResultAsync(
        int labTestId,
        ClinicalActor actor,
        LabResultUpdate update,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LabWorklistItem>> SearchAsync(
        LabQuery query,
        ClinicalActor actor,
        CancellationToken cancellationToken = default);
}

public sealed class LabTestService : ILabTestService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<LabTestService> _logger;

    public LabTestService(ApplicationDbContext db, ILogger<LabTestService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<int> RequestAsync(
        int consultationId,
        ClinicalActor actor,
        LabRequestDraft draft,
        CancellationToken cancellationToken = default)
    {
        var consultation = await _db.Consultations
            .FirstOrDefaultAsync(row => row.Id == consultationId, cancellationToken)
            ?? throw new ClinicalRuleException("Consultation not found.");

        ClinicalAuthorization.EnsureCanEdit(consultation, actor);

        var name = draft.TestName.Trim();
        if (name.Length == 0)
            throw new ClinicalRuleException("Laboratory test name is required.");
        if (name.Length > 120)
            throw new ClinicalRuleException("Laboratory test name must be 120 characters or fewer.");
        if (draft.Price < 0)
            throw new ClinicalRuleException("Laboratory test price cannot be negative.");

        var test = new LabTest
        {
            ConsultationId = consultation.Id,
            TestName = name,
            Price = decimal.Round(draft.Price, 2),
            Status = LabTestStatus.Requested,
            RequestedAt = DateTime.UtcNow
        };
        _db.LabTests.Add(test);
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Requested lab test {LabTestId} for consultation {ConsultationId}.", test.Id, consultationId);
        return test.Id;
    }

    public async Task RecordResultAsync(
        int labTestId,
        ClinicalActor actor,
        LabResultUpdate update,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (ClinicalRole.Doctor or ClinicalRole.Admin))
            throw new ClinicalRuleException("Only a doctor can record laboratory results.");

        var test = await _db.LabTests.FirstOrDefaultAsync(row => row.Id == labTestId, cancellationToken)
            ?? throw new ClinicalRuleException("Laboratory test not found.");

        if (test.Status == LabTestStatus.Cancelled)
            throw new ClinicalRuleException("A cancelled laboratory test cannot be updated.");
        if (update.Status == LabTestStatus.Requested)
            throw new ClinicalRuleException("Record a result or cancel the test instead of moving it back to requested.");

        var result = string.IsNullOrWhiteSpace(update.Result) ? null : update.Result.Trim();
        var notes = string.IsNullOrWhiteSpace(update.ResultNotes) ? null : update.ResultNotes.Trim();
        if (result is { Length: > 2000 } || notes is { Length: > 2000 })
            throw new ClinicalRuleException("Laboratory result text must be 2000 characters or fewer.");
        if (update.Status == LabTestStatus.Completed && result is null)
            throw new ClinicalRuleException("A result is required to complete a laboratory test.");

        test.Status = update.Status;
        test.Result = result;
        test.ResultNotes = notes;
        test.ResultedAt = update.Status == LabTestStatus.Completed ? DateTime.UtcNow : test.ResultedAt;
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated lab test {LabTestId} to {Status}.", labTestId, update.Status);
    }

    public async Task<PagedResult<LabWorklistItem>> SearchAsync(
        LabQuery query,
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (ClinicalRole.Doctor or ClinicalRole.Admin))
            throw new ClinicalRuleException("Only clinical staff can view the laboratory worklist.");

        IQueryable<LabTest> records = _db.LabTests
            .AsNoTracking()
            .Include(test => test.Consultation);

        if (actor.Role == ClinicalRole.Doctor)
            records = records.Where(test => test.Consultation.TreatingDoctorUserId == actor.UserId);

        if (query.Status is not null)
            records = records.Where(test => test.Status == query.Status);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            records = records.Where(test =>
                test.TestName.Contains(term)
                || test.Consultation.PatientName.Contains(term));
        }

        records = records
            .OrderBy(test => test.Status == LabTestStatus.Completed)
            .ThenBy(test => test.RequestedAt);

        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var total = await records.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);
        var items = await records
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(test => new LabWorklistItem(
                test.Id,
                test.ConsultationId,
                test.Consultation.PatientName,
                test.Consultation.TreatingDoctorName,
                test.TestName,
                test.Status,
                test.Price,
                test.Result,
                test.RequestedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<LabWorklistItem>(items, page, pageSize, total);
    }
}
