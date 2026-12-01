using MataHR.Accounts.Contracts;
using MataHR.Common.Contracts;
using MataHR.Permissions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.AspNetCore.Mvc;

namespace MataHR.HttpApi;

// Translate account administration requests to application service calls and leave access checks to that service.
[Authorize, Route("api/admin"), ApiController]
public class AccountsController(IAccountsAppService service) : AbpController
{
    [Authorize(WorkforcePermissions.Accounts), HttpGet("overview")]
    public Task<AdminOverviewDto> Overview() => service.GetOverviewAsync();
    [HttpGet("employee-links")]
    public Task<List<EmployeeLinkDto>> EmployeeLinks() => service.GetEmployeeLinksAsync();
    [HttpGet("role-permissions")]
    public Task<List<RoleGrantDto>> Grants(string role) => service.GetRoleGrantsAsync(role);
    [HttpGet("accounts")]
    public Task<Page<AccountDto>> Accounts([FromQuery] PageQuery input) => service.GetListAsync(input);
    [HttpPost("accounts")]
    public async Task<ActionResult<AccountDto>> Create(AccountInput input)
    {
        var (account, errors) = await service.CreateAsync(input);
        if (account is null)
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["account"] = errors }));

        return account;
    }
    [HttpPut("accounts/{id:guid}/active")]
    public Task<AccountDto> Active(Guid id, ActiveAccountInput input) => service.SetActiveAsync(id, input);
    [HttpGet("audit")]
    public Task<Page<AuditDto>> Audit([FromQuery] PageQuery input) => service.GetAuditAsync(input);
    [HttpPut("accounts/{id:guid}")]
    public Task<AccountDto> Update(Guid id, AccountUpdateInput input) => service.UpdateAsync(id, input);
    [HttpPut("role-permissions")]
    public Task SetPermission(RolePermissionInput input) => service.SetRolePermissionAsync(input);
}
