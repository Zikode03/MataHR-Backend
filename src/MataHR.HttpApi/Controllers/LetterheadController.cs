using MataHR.Organisation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace MataHR.HttpApi;

[Authorize, ApiController, Route("api/organisation/letterheads")]
public class LetterheadController(ILetterheadAppService service) : AbpController
{
    [HttpGet]
    public Task<LetterheadSettings> Get() => service.GetAsync();

    [HttpPut]
    public Task<LetterheadSettings> Save(LetterheadSettings input) => service.SaveAsync(input);
}
