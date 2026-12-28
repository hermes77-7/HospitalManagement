using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Medical;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Medical;

public interface IMedicineService
{
    Task<PagedResult<MedicineSummary>> SearchAsync(MedicineQuery query, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MedicineSummary>> ListActiveAsync(CancellationToken cancellationToken = default);

    Task<int> SaveAsync(MedicineDraft draft, ClinicalActor actor, CancellationToken cancellationToken = default);
}

public sealed class MedicineService : IMedicineService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<MedicineService> _logger;

    public MedicineService(ApplicationDbContext db, ILogger<MedicineService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<MedicineSummary>> SearchAsync(
        MedicineQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Medicine> records = _db.Medicines.AsNoTracking();
        if (query.ActiveOnly)
            records = records.Where(medicine => medicine.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            records = records.Where(medicine =>
                medicine.Name.Contains(term)
                || medicine.Strength.Contains(term)
                || medicine.Form.Contains(term));
        }

        records = records.OrderBy(medicine => medicine.Name).ThenBy(medicine => medicine.Strength);
        var pageSize = Math.Clamp(query.PageSize, 1, 50);
        var total = await records.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, totalPages);
        var items = await records
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(medicine => new MedicineSummary(
                medicine.Id,
                medicine.Name,
                medicine.Strength,
                medicine.Form,
                medicine.UnitPrice,
                medicine.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<MedicineSummary>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<MedicineSummary>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Medicines
            .AsNoTracking()
            .Where(medicine => medicine.IsActive)
            .OrderBy(medicine => medicine.Name)
            .Select(medicine => new MedicineSummary(
                medicine.Id,
                medicine.Name,
                medicine.Strength,
                medicine.Form,
                medicine.UnitPrice,
                medicine.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> SaveAsync(
        MedicineDraft draft,
        ClinicalActor actor,
        CancellationToken cancellationToken = default)
    {
        if (actor.Role is not (ClinicalRole.Doctor or ClinicalRole.Admin))
            throw new ClinicalRuleException("Only a doctor or an administrator can manage medicines.");

        var name = draft.Name.Trim();
        var strength = draft.Strength.Trim();
        var form = draft.Form.Trim();
        if (name.Length == 0)
            throw new ClinicalRuleException("Medicine name is required.");
        if (name.Length > 120 || strength.Length > 60 || form.Length > 60)
            throw new ClinicalRuleException("Medicine name, strength, or form is too long.");
        if (draft.UnitPrice < 0)
            throw new ClinicalRuleException("Medicine price cannot be negative.");

        var lowered = name.ToLower();
        var duplicate = await _db.Medicines.AnyAsync(
            medicine => medicine.Id != draft.Id && medicine.Name.ToLower() == lowered,
            cancellationToken);
        if (duplicate)
            throw new ClinicalRuleException("A medicine with that name already exists.");

        Medicine medicine;
        if (draft.Id == 0)
        {
            medicine = new Medicine();
            _db.Medicines.Add(medicine);
        }
        else
        {
            medicine = await _db.Medicines.FirstOrDefaultAsync(row => row.Id == draft.Id, cancellationToken)
                ?? throw new ClinicalRuleException("Medicine not found.");
        }

        medicine.Name = name;
        medicine.Strength = strength;
        medicine.Form = form;
        medicine.UnitPrice = decimal.Round(draft.UnitPrice, 2);
        medicine.IsActive = draft.IsActive;
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Saved medicine {MedicineId}.", medicine.Id);
        return medicine.Id;
    }
}
