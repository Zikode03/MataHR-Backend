using MataHR.Common;

namespace MataHR.Policies;

public class CompanyPolicyAcknowledgement : WorkforceEntity
{
    public Guid PolicyId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset AcknowledgedAt { get; private set; }

    protected CompanyPolicyAcknowledgement() { }

    public CompanyPolicyAcknowledgement(Guid policyId, Guid userId, DateTimeOffset acknowledgedAt)
    {
        PolicyId = policyId;
        UserId = userId;
        AcknowledgedAt = acknowledgedAt;
    }
}
