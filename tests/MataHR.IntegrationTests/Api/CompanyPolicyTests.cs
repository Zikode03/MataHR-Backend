using System.Net;
using System.Net.Http.Json;
using MataHR.Common.Contracts;
using MataHR.Policies.Contracts;
using Xunit;

namespace MataHR.IntegrationTests;

public class CompanyPolicyTests(MataHrApiFixture fixture) : IClassFixture<MataHrApiFixture>
{
    [Fact]
    public async Task HRCreatesAndPublishesPolicyAndOnlyUsersInThatTenantCanReadOrAcknowledgeIt()
    {
        using var hr = await fixture.Client("hr");
        using var employee = await fixture.Client("alice");
        using var foreign = await fixture.Client("foreign");
        const string route = "/api/company-policies";
        var pdf = Convert.ToBase64String("%PDF-1.7\nCompany policy"u8);
        var input = new CompanyPolicyInput("Office policy", "Read the attached handbook.", "handbook.pdf", pdf);
        using var denied = await employee.PostAsJsonAsync(route, input);
        Assert.True(denied.StatusCode == HttpStatusCode.Forbidden, await denied.Content.ReadAsStringAsync() + fixture.Logs.Text);
        using var creation = await hr.PostAsJsonAsync(route, input);
        Assert.True(creation.IsSuccessStatusCode, await creation.Content.ReadAsStringAsync());
        var draft = (await creation.Content.ReadFromJsonAsync<CompanyPolicyDetail>())!;
        var policyUrl = route + "/" + draft.Id;

        var employeeList = (await employee.GetFromJsonAsync<Page<CompanyPolicySummary>>(route))!;
        Assert.DoesNotContain(employeeList.Items, row => row.Id == draft.Id);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync(policyUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync(policyUrl + "/download")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.PostAsync(policyUrl + "/acknowledge", null)).StatusCode);

        using var update = await hr.PutAsJsonAsync(policyUrl, input with
        {
            Body = "Updated handbook introduction.",
            ContentBase64 = null,
            ConcurrencyStamp = draft.ConcurrencyStamp
        });
        Assert.True(update.IsSuccessStatusCode, await update.Content.ReadAsStringAsync());
        var updated = (await update.Content.ReadFromJsonAsync<CompanyPolicyDetail>())!;
        using var publish = await hr.PostAsJsonAsync(policyUrl + "/publish", new PolicyPublishInput(updated.ConcurrencyStamp));
        Assert.True(publish.IsSuccessStatusCode, await publish.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, (await foreign.GetAsync(policyUrl)).StatusCode);

        var published = (await employee.GetFromJsonAsync<CompanyPolicyDetail>(policyUrl))!;
        Assert.Equal("Updated handbook introduction.", published.Body);
        Assert.NotNull(published.PublishedAt);
        Assert.Null(published.AcknowledgedAt);
        Assert.Equal(pdf, (await employee.GetFromJsonAsync<PolicyPdf>(policyUrl + "/download"))!.ContentBase64);
        (await employee.PostAsync(policyUrl + "/acknowledge", null)).EnsureSuccessStatusCode();
        var confirmed = (await employee.GetFromJsonAsync<CompanyPolicyDetail>(policyUrl))!;
        Assert.NotNull(confirmed.AcknowledgedAt);
        (await employee.PostAsync(policyUrl + "/acknowledge", null)).EnsureSuccessStatusCode();
        Assert.Equal(confirmed.AcknowledgedAt,
            (await employee.GetFromJsonAsync<CompanyPolicyDetail>(policyUrl))!.AcknowledgedAt);
        var hrList = (await hr.GetFromJsonAsync<Page<CompanyPolicySummary>>(route))!;
        Assert.Equal(1, Assert.Single(hrList.Items, row => row.Id == draft.Id).AcknowledgementCount);
        Assert.False((await hr.PutAsJsonAsync(policyUrl, input with
        {
            ConcurrencyStamp = published.ConcurrencyStamp
        })).IsSuccessStatusCode);
    }
}
