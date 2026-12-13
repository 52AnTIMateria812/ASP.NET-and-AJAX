namespace SecureFilesMvc.Web.Models.ThreatModel;

public sealed record Threat(
    string Id,
    StrideCategory Category,
    string Title,
    string Description,
    string TrustBoundaryId,
    double RiskScore,
    IReadOnlyList<string> Mitigations);
