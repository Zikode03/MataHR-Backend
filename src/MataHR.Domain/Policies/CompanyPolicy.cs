using MataHR.Common;

namespace MataHR.Policies;

public class CompanyPolicy : WorkforceRow
{
    public string Title { get; private set; } = "";
    [Volo.Abp.Auditing.DisableAuditing]
    public string Body { get; private set; } = "";
    public string? FileName { get; private set; }
    [Volo.Abp.Auditing.DisableAuditing]
    public byte[]? Pdf { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }

    protected CompanyPolicy() { }

    public CompanyPolicy(string title, string body, string? fileName, byte[]? pdf)
    {
        Revise(title, body, fileName, pdf);
    }

    public void Revise(string title, string body, string? fileName, byte[]? pdf)
    {
        EnsureDraft();
        DomainGuard.Against(string.IsNullOrWhiteSpace(body) && pdf is null,
            "PolicyContentRequired", "Write the policy or attach a PDF.");
        Title = DomainGuard.Text(title, "Title", 180);
        DomainGuard.Against(body.Length > 40000, "PolicyTooLong", "Policy text must be 40,000 characters or fewer.");
        Body = body.Trim();
        FileName = pdf is null ? null : DomainGuard.Text(fileName ?? "", "File name", 180);
        Pdf = pdf;
    }

    public void Publish(DateTimeOffset now)
    {
        EnsureDraft();
        PublishedAt = now;
    }

    // Published content stays fixed so acknowledgements always refer to the document that was read.
    private void EnsureDraft() =>
        DomainGuard.Against(PublishedAt.HasValue, "PolicyAlreadyPublished", "Published policies cannot be changed.");
}
