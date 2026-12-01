using MataHR.Auditing;
using MataHR.Common;
using MataHR.Common.Contracts;
using MataHR.Employees;
using MataHR.Permissions;
using MataHR.Policies.Contracts;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Domain.Repositories;

namespace MataHR.Policies;

public class CompanyPoliciesAppService(IRepository<Employee, Guid> employees,
    IRepository<WorkforceAudit, Guid> audit, IRepository<CompanyPolicy, Guid> policies,
    IRepository<CompanyPolicyAcknowledgement, Guid> acknowledgements)
    : WorkforceService(employees, audit), ICompanyPoliciesAppService
{
    private async Task<bool> CanManageAsync() =>
        Hr && await AuthorizationService.IsGrantedAsync(WorkforcePermissions.PeopleWrite);

    public virtual async Task<Page<CompanyPolicySummary>> GetListAsync(PageQuery input)
    {
        PageBounds(input);
        var manage = await CanManageAsync();
        var tenant = TenantId;
        var actor = Actor;
        var visible = (await policies.GetQueryableAsync()).Where(policy =>
            policy.TenantId == tenant && (manage || policy.PublishedAt != null));
        var receipts = (await acknowledgements.GetQueryableAsync()).Where(row => row.TenantId == tenant);
        var total = await Queries.LongCountAsync(visible);
        // Project metadata only. The attachment is fetched separately on demand.
        var rows = await Queries.ToListAsync(visible.OrderByDescending(policy => policy.PublishedAt)
            .ThenBy(policy => policy.Title).ThenBy(policy => policy.Id)
            .Skip(input.SkipCount).Take(input.MaxResultCount)
            .Select(policy => new CompanyPolicySummary(policy.Id, policy.Title, policy.PublishedAt,
                receipts.Where(row => row.PolicyId == policy.Id && row.UserId == actor)
                    .Select(row => (DateTimeOffset?)row.AcknowledgedAt).FirstOrDefault(),
                manage ? receipts.Count(row => row.PolicyId == policy.Id) : null)));
        return new(total, rows);
    }

    public virtual async Task<CompanyPolicyDetail> GetAsync(Guid id)
    {
        var policy = await ReadableAsync(id);
        var receipt = await FindAcknowledgementAsync(id);
        return Detail(policy, receipt?.AcknowledgedAt);
    }

    [Authorize(WorkforcePermissions.PeopleWrite)]
    public virtual async Task<CompanyPolicyDetail> CreateAsync(CompanyPolicyInput input)
    {
        Allow(Hr);
        var pdf = ReadPdf(input.ContentBase64);
        var policy = New(new CompanyPolicy(input.Title, input.Body ?? "", input.FileName, pdf));
        await policies.InsertAsync(policy);
        await Audit("Policy.DraftCreated", policy.Id);
        return Detail(policy);
    }

    [Authorize(WorkforcePermissions.PeopleWrite)]
    public virtual async Task<CompanyPolicyDetail> UpdateAsync(Guid id, CompanyPolicyInput input)
    {
        Allow(Hr);
        var policy = await Get(policies, id);
        Stamp(policy, input.ConcurrencyStamp);
        var replacement = ReadPdf(input.ContentBase64);
        var pdf = replacement ?? (input.RemoveAttachment ? null : policy.Pdf);
        policy.Revise(input.Title, input.Body ?? "", replacement is null ? policy.FileName : input.FileName, pdf);
        await policies.UpdateAsync(policy, autoSave: true);
        return Detail(policy);
    }

    [Authorize(WorkforcePermissions.PeopleWrite)]
    public virtual async Task PublishAsync(Guid id, PolicyPublishInput input)
    {
        Allow(Hr);
        var policy = await Get(policies, id);
        Stamp(policy, input.ConcurrencyStamp);
        policy.Publish(Now);
        await policies.UpdateAsync(policy);
        await Audit("Policy.Published", id);
    }

    public virtual async Task<PolicyPdf> DownloadAsync(Guid id)
    {
        var policy = await ReadableAsync(id);
        Require(policy.Pdf is not null, "This policy has no PDF attachment.");
        return new(policy.FileName!, "application/pdf", Convert.ToBase64String(policy.Pdf!));
    }

    [SerializableCommand]
    public virtual async Task AcknowledgeAsync(Guid id)
    {
        var policy = await Get(policies, id);
        Allow(policy.PublishedAt.HasValue);
        if (await FindAcknowledgementAsync(id) is not null)
            return;
        await acknowledgements.InsertAsync(New(new CompanyPolicyAcknowledgement(id, Actor, Now)));
        await Audit("Policy.Acknowledged", id);
    }

    private async Task<CompanyPolicy> ReadableAsync(Guid id)
    {
        var policy = await Get(policies, id);
        Allow(policy.PublishedAt.HasValue || await CanManageAsync());
        return policy;
    }

    private Task<CompanyPolicyAcknowledgement?> FindAcknowledgementAsync(Guid id) =>
        acknowledgements.FindAsync(row => row.TenantId == TenantId && row.PolicyId == id && row.UserId == Actor);

    private static CompanyPolicyDetail Detail(CompanyPolicy policy, DateTimeOffset? acknowledgedAt = null) =>
        new(policy.Id, policy.Title, policy.Body, policy.FileName, policy.PublishedAt, acknowledgedAt, policy.ConcurrencyStamp);

    private static byte[]? ReadPdf(string? data)
    {
        if (string.IsNullOrEmpty(data)) return null;
        Require(data.Length <= 7 * 1024 * 1024, "Policy PDF must be 5 MB or smaller.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(data); }
        catch (FormatException) { throw new Volo.Abp.UserFriendlyException("Choose a valid PDF."); }

        Require(bytes.Length <= 5 * 1024 * 1024 && bytes.AsSpan().StartsWith("%PDF-"u8),
            "Choose a valid PDF that is 5 MB or smaller.");
        return bytes;
    }
}
