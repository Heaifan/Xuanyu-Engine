namespace XuanYu.Core.Xyl;

public sealed record XylExperimentNumericSummary(string Name, int Count,
    double Minimum, double Maximum, double Mean, double Median,
    double FirstQuartile, double ThirdQuartile, double PopulationStandardDeviation);

public sealed record XylExperimentBooleanSummary(string Name, int TrueCount, int FalseCount)
{
    public int Count => TrueCount + FalseCount;
    public double TrueRatio => (double)TrueCount / Count;
}

public sealed record XylExperimentGroupStatistics(int CaseIndex, Guid? ObjectId, Guid ModelId,
    int? CombinationIndex, int Completed, int Failed,
    IReadOnlyList<XylExperimentNumericSummary> Numeric,
    IReadOnlyList<XylExperimentBooleanSummary> Boolean)
{
    public int Succeeded => Completed - Failed;
}

public sealed record XylExperimentStatisticsResult(int Seed, int PlannedRuns, bool Cancelled,
    IReadOnlyList<XylExperimentGroupStatistics> Groups)
{
    public int Completed => Groups.Sum(g => g.Completed);
    public int Failed => Groups.Sum(g => g.Failed);
    public int Succeeded => Completed - Failed;
}