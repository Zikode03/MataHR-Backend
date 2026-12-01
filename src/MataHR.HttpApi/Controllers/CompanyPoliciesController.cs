using MataHR.Common.Contracts;
using MataHR.Policies.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace MataHR.HttpApi;

[Authorize, ApiController, Route("api/company-policies")]
public class CompanyPoliciesController(ICompanyPoliciesAppService service) : AbpController
{
    [HttpGet]
    public Task<Page<CompanyPolicySummary>> List([FromQuery] PageQuery input) => service.GetListAsync(input);

    [HttpGet("{id:guid}")]
    public Task<CompanyPolicyDetail> Read(Guid id) => service.GetAsync(id);

    [HttpPost]
    public Task<CompanyPolicyDetail> Create(CompanyPolicyInput input) => service.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public Task<CompanyPolicyDetail> Update(Guid id, CompanyPolicyInput input) => service.UpdateAsync(id, input);

    [HttpPost("{id:guid}/publish")]
    public Task Publish(Guid id, PolicyPublishInput input) => service.PublishAsync(id, input);

    [HttpGet("{id:guid}/download")]
    public Task<PolicyPdf> Download(Guid id) => service.DownloadAsync(id);

    [HttpPost("{id:guid}/acknowledge")]
    public Task Acknowledge(Guid id) => service.AcknowledgeAsync(id);
}
