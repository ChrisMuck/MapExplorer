#nullable enable
using Game.Core;

namespace Game.App
{

public sealed class ScoutMissionResolutionResult
{
    public ScoutMissionResolutionResult(string missionId, ScoutMissionStatus status, ScoutReportState? report, string? summary = null)
    {
        MissionId = missionId;
        Status = status;
        Report = report;
        Summary = summary;
    }

    /// <summary>What happened, in words, when there is no report (a scout went missing).</summary>
    public string? Summary { get; }

    public string MissionId { get; }

    public ScoutMissionStatus Status { get; }

    public ScoutReportState? Report { get; }
}
}
