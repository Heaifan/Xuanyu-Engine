namespace XuanYu.Core.Xyl;

// StepId 为空时，Name 指向复合模型自身的输入参数。
public sealed record XylCompositeSource(Guid? StepId, string Name);