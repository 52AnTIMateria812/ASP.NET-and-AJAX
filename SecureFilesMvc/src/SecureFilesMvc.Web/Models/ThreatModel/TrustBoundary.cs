namespace SecureFilesMvc.Web.Models.ThreatModel;

public sealed record TrustBoundary(
    string Id,
    string Name,
    string CrossingData,
    IReadOnlyList<string> Controls);
