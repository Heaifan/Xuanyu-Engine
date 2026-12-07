namespace XuanYu.Core.Xyl;

public sealed record XylCompositeStep(Guid Id, Guid ModelId, string Name,
    IReadOnlyList<XylCompositeBinding> Bindings)
{
    public XylModelDefinition? InlineFormula { get; init; }
    // Guid.Empty 仅表示无资产引用，不是资源身份。
    public IXylExecutableModel ResolveModel(Func<Guid, IXylExecutableModel?> resolveModel)
    {
        if (InlineFormula is { } formula)
        {
            if (ModelId != Guid.Empty)
                throw new XylModelException($"步骤 {Name} 不能同时引用资产和定义自由公式。");
            return XylInlineFormula.Compile(formula);
        }
        if (ModelId == Guid.Empty)
            throw new XylModelException($"步骤 {Name} 缺少模型引用或自由公式。");
        return resolveModel(ModelId) ??
            throw new XylModelException($"子模型 {Name} 引用的模型不存在：{ModelId}");
    }
}