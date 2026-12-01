using System.Text.Json;
using MataHR.Auditing;
using MataHR.Common;
using MataHR.Employees;
using MataHR.Organisation.Contracts;
using MataHR.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace MataHR.Organisation;

[Authorize(WorkforcePermissions.PeopleWrite)]
public class LetterheadAppService(IRepository<Employee, Guid> workers,
    IRepository<WorkforceAudit, Guid> audits, IRepository<CompanyLetterhead, Guid> settings)
    : WorkforceService(workers, audits), ILetterheadAppService
{
    public virtual async Task<LetterheadSettings> GetAsync()
    {
        var row = await settings.FindAsync(item => item.TenantId == TenantId);
        return row is null
            ? new LetterheadSettings([], null, null)
            : JsonSerializer.Deserialize<LetterheadSettings>(row.Content)! with { ConcurrencyStamp = row.ConcurrencyStamp };
    }

    [SerializableCommand]
    public virtual async Task<LetterheadSettings> SaveAsync(LetterheadSettings input)
    {
        Allow(Hr);
        Require(input.Profiles is { Count: <= 10 }, "A workspace can have up to ten letterheads.");
        Require(input.Profiles.All(profile => profile.Id != Guid.Empty) &&
            input.Profiles.Select(profile => profile.Id).Distinct().Count() == input.Profiles.Count,
            "Each letterhead needs a unique identifier.");
        Require(input.DefaultId == null ? input.Profiles.Count == 0 :
            input.Profiles.Any(profile => profile.Id == input.DefaultId), "Choose a default letterhead.");
        var profiles = input.Profiles.Select(Validate).ToArray();
        Require(profiles.Select(profile => profile.LegalName).Distinct(StringComparer.OrdinalIgnoreCase).Count() ==
            profiles.Length, "Use a unique legal name for each letterhead.");
        Require(profiles.Sum(profile => (long)(profile.Header?.Length ?? 0) + (profile.Footer?.Length ?? 0) +
            (profile.Logo?.Length ?? 0)) <= 5 * 1024 * 1024, "Letterhead artwork exceeds the workspace storage limit.");

        var row = await settings.FindAsync(item => item.TenantId == TenantId);
        var content = JsonSerializer.Serialize(new LetterheadSettings(profiles, input.DefaultId, null));
        if (row is null)
        {
            Require(input.ConcurrencyStamp is null, "Letterheads changed. Reload and try again.");
            row = New(new CompanyLetterhead());
            row.Replace(content);
            await settings.InsertAsync(row);
        }
        else
        {
            Stamp(row, input.ConcurrencyStamp);
            row.Replace(content);
            await settings.UpdateAsync(row);
        }

        await Audit("Letterhead.SettingsUpdated", row.Id);
        await Flush();
        return new LetterheadSettings(profiles, input.DefaultId, row.ConcurrencyStamp);
    }

    private static LetterheadProfile Validate(LetterheadProfile profile)
    {
        Require(!string.IsNullOrWhiteSpace(profile.LegalName) && profile.LegalName.Trim().Length <= 180 &&
            (profile.TradingName?.Length ?? 0) <= 180 && (profile.ContactDetails?.Length ?? 0) <= 1000,
            "Enter a legal name and keep contact details within 1,000 characters.");
        foreach (var image in new[] { profile.Header, profile.Footer, profile.Logo })
        {
            if (image is null) continue;
            const string prefix = "data:image/png;base64,";
            Require(image.StartsWith(prefix, StringComparison.Ordinal) && image.Length <= 700 * 1024,
                "Choose a PNG image of 500 KB or less.");
            try
            {
                var bytes = Convert.FromBase64String(image[prefix.Length..]);
                Require(bytes.Length <= 500 * 1024 &&
                    bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
                    "Choose a valid PNG image.");
            }
            catch (FormatException) { throw new Volo.Abp.UserFriendlyException("Choose a valid PNG image."); }
        }
        return profile with { LegalName = profile.LegalName.Trim(), TradingName = profile.TradingName?.Trim(),
            ContactDetails = profile.ContactDetails?.Trim() };
    }
}
