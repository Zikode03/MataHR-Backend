using System.Net;
using System.Net.Http.Json;
using MataHR.Organisation.Contracts;
using Xunit;

namespace MataHR.IntegrationTests;

public class LetterheadTests(MataHrApiFixture fixture) : IClassFixture<MataHrApiFixture>
{
    [Fact]
    public async Task StoresDefaultAndArtworkWithoutSharingAcrossTenants()
    {
        using var hr = await fixture.Client("hr");
        using var otherHr = await fixture.Client("hr2");
        using var employee = await fixture.Client("alice");
        using var foreign = await fixture.Client("foreign");
        const string route = "/api/organisation/letterheads";
        const string png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aKl0AAAAASUVORK5CYII=";
        var first = new LetterheadProfile(Guid.NewGuid(), "First employer", null, null, png, png, null);
        var second = new LetterheadProfile(Guid.NewGuid(), "Second employer", "Second", "Contact information", null, null, png);
        var input = new LetterheadSettings([first, second], second.Id, null);

        Assert.Equal(HttpStatusCode.Forbidden, (await employee.PutAsJsonAsync(route, input)).StatusCode);
        using var response = await hr.PutAsJsonAsync(route, input);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var saved = (await otherHr.GetFromJsonAsync<LetterheadSettings>(route))!;
        Assert.Equal(second.Id, saved.DefaultId);
        Assert.Equal(first, saved.Profiles[0]);
        Assert.Empty((await foreign.GetFromJsonAsync<LetterheadSettings>(route))!.Profiles);
        Assert.False((await otherHr.PutAsJsonAsync(route, input)).IsSuccessStatusCode);
    }
}
