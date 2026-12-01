using System.ComponentModel.DataAnnotations;
using MataHR.Common.Contracts;
using Volo.Abp.Application.Services;

namespace MataHR.Policies.Contracts;

public record CompanyPolicySummary(Guid Id, string Title, DateTimeOffset? PublishedAt,
    DateTimeOffset? AcknowledgedAt, int? AcknowledgementCount);
public record CompanyPolicyDetail(Guid Id, string Title, string Body, string? FileName,
    DateTimeOffset? PublishedAt, DateTimeOffset? AcknowledgedAt, string ConcurrencyStamp);
public record CompanyPolicyInput([Required, StringLength(180)] string Title,
    [StringLength(40000)] string? Body, string? FileName, string? ContentBase64,
    bool RemoveAttachment = false, string? ConcurrencyStamp = null);
public record PolicyPublishInput(string ConcurrencyStamp);
public record PolicyPdf(string Name, string ContentType, string ContentBase64);

public interface ICompanyPoliciesAppService : IApplicationService
{
    Task<Page<CompanyPolicySummary>> GetListAsync(PageQuery input);
    Task<CompanyPolicyDetail> GetAsync(Guid id);
    Task<CompanyPolicyDetail> CreateAsync(CompanyPolicyInput input);
    Task<CompanyPolicyDetail> UpdateAsync(Guid id, CompanyPolicyInput input);
    Task PublishAsync(Guid id, PolicyPublishInput input);
    Task<PolicyPdf> DownloadAsync(Guid id);
    Task AcknowledgeAsync(Guid id);
}
