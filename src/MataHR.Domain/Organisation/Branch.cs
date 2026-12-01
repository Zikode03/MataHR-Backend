using MataHR.Common;

namespace MataHR.Organisation;
[Volo.Abp.Auditing.DisableAuditing]
public class Branch : WorkforceRow
{
    public string Name { get; private set; } = "";

    public string? Location { get; private set; }

    protected Branch() { }

    public Branch(string name, string? location = null)
    {
        Name = DomainGuard.Text(name, "Name", 160);
        // Imported branches can have no known physical location.
        Location = location is null ? null : DomainGuard.Text(location, "Location", 250);
    }
}
