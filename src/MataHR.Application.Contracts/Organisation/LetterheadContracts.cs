using Volo.Abp.Application.Services;

namespace MataHR.Organisation.Contracts;

public record LetterheadProfile(Guid Id, string LegalName, string? TradingName, string? ContactDetails,
    string? Header, string? Footer, string? Logo);
public record LetterheadSettings(IReadOnlyList<LetterheadProfile> Profiles, Guid? DefaultId, string? ConcurrencyStamp);

public interface ILetterheadAppService : IApplicationService
{
    Task<LetterheadSettings> GetAsync();
    Task<LetterheadSettings> SaveAsync(LetterheadSettings input);
}
