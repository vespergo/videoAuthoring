namespace DvdBurner.Models;

public enum JobStage
{
    Idle,
    Probing,
    Transcoding,
    Authoring,
    Burning,
    Done,
    Failed,
    Cancelled
}

public sealed record JobProgress(
    JobStage Stage,
    int      PercentOverall,  // 0–100
    string   Message);
