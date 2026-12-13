namespace SecureFilesMvc.Web.Models.ThreatModel;

public enum BacklogStatus
{
    Open,
    InProgress,
    Done
}

public enum BacklogPriority
{
    Low,
    Medium,
    High,
    Critical
}

public sealed record SecurityBacklogItem(
    string Id,
    string ThreatId,
    string Title,
    BacklogPriority Priority,
    BacklogStatus Status,
    string MitigationSummary);
