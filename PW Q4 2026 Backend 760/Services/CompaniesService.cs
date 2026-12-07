using Google.Cloud.Firestore;
using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

public class CompaniesService
{
    private readonly FirebaseService _firebase;
    private readonly CollectionReference _companies;

    public CompaniesService(FirebaseService firebase)
    {
        _firebase = firebase;
        _companies = firebase.GetCollection(Collections.Companies);
    }

    public async Task<List<Company>> ListAsync(string? status, bool? active)
    {
        Query query = _companies;

        if (!string.IsNullOrWhiteSpace(status))
            query = query.WhereEqualTo(nameof(Company.Status), status.Trim());
        if (active.HasValue)
            query = query.WhereEqualTo(nameof(Company.IsActive), active.Value);

        var snapshot = await query.GetSnapshotAsync();
        return snapshot.Documents
            .Select(d => d.ConvertTo<Company>())
            .OrderBy(c => c.Name)
            .ToList();
    }

    public async Task<Company?> GetByIdAsync(string id)
    {
        var snapshot = await _companies.Document(id).GetSnapshotAsync();
        return snapshot.Exists ? snapshot.ConvertTo<Company>() : null;
    }

    public async Task<Company> GetOrThrowAsync(string id) =>
        await GetByIdAsync(id) ?? throw AppException.NotFound("Empresa no encontrada.");

    private async Task SaveAsync(Company company)
    {
        company.UpdatedAt = DateTime.UtcNow;
        await _companies.Document(company.Id).SetAsync(company);
    }
    public async Task<Company> UpdateAsync(string id, ActualizarCompaniesDto dto)
    {
        var company = await GetOrThrowAsync(id);
        var nameChanged = false;

        if (!string.IsNullOrWhiteSpace(dto.Name) && dto.Name.Trim() != company.Name)
        {
            company.Name = dto.Name.Trim();
            nameChanged = true;
        }
        if (!string.IsNullOrWhiteSpace(dto.ContactEmail)) company.ContactEmail = dto.ContactEmail.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(dto.Phone)) company.Phone = dto.Phone.Trim();
        if (dto.Address is not null) company.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();
        if (dto.Description is not null) company.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();

        await SaveAsync(company);

        if (nameChanged) await PropagateNameAsync(company);
        return company;
    }
    public async Task<Company> ReviewAsync(string id, string newStatus, string adminId)
    {
        var company = await GetOrThrowAsync(id);

        company.Status = newStatus;
        company.ReviewedBy = adminId;
        company.ReviewedAt = DateTime.UtcNow;

        await SaveAsync(company);
        return company;
    }
    public async Task<Company> SetActiveAsync(string id, bool isActive)
    {
        var company = await GetOrThrowAsync(id);
        company.IsActive = isActive;

        await SaveAsync(company);
        return company;
    }

   
    private async Task PropagateNameAsync(Company company)
    {
        var positions = await _firebase.GetCollection(Collections.Plazas)
            .WhereEqualTo(nameof(Plazas.CompanyId), company.Id)
            .GetSnapshotAsync();
        if (positions.Count == 0) return;

        var batch = _firebase.Db.StartBatch();
        foreach (var doc in positions.Documents)
            batch.Update(doc.Reference, nameof(Plazas.CompanyName), company.Name);
        await batch.CommitAsync();
    }
}



