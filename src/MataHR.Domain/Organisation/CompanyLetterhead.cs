using MataHR.Common;
using Volo.Abp.Auditing;

namespace MataHR.Organisation;

[DisableAuditing]
public class CompanyLetterhead : WorkforceRow
{
    public string Content { get; private set; } = "{}";

    public void Replace(string content) => Content = content;
}
