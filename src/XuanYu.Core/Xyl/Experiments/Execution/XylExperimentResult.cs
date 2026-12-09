namespace XuanYu.Core.Xyl;

public sealed record XylExperimentSample(int CaseIndex, Guid? ObjectId, Guid ModelId,
    int CombinationIndex, int RepeatIndex, IReadOnlyDictionary<string, XylValue> Inputs,
    IReadOnlyDictionary<string, XylValue>? Outputs, string? Error)
{
    public bool Succeeded => Error is null;
}

public sealed record XylExperimentProgress(int Completed, int Total);

public sealed record XylExperimentResult(int Seed, int PlannedRuns, bool Cancelled,
    IReadOnlyList<XylExperimentSample> Samples);