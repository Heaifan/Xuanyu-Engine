using XuanYu.Core.Xyl;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.Xyl;

public sealed partial class XylCompositeEditSession
{
    public Guid AddFormula(ProjectResources resources, string name, XylModelOutput output,
        IReadOnlyList<XylModelParameter>? parameters = null)
    {
        var id = Guid.NewGuid();
        var formula = XylInlineFormula.Create(name, output, parameters);
        var step = new XylCompositeStep(id, Guid.Empty, name, []) { InlineFormula = formula };
        Apply(resources, Definition with { Steps = [..Definition.Steps, step] });
        return id;
    }

    public void SetFormula(ProjectResources resources, Guid stepId, XylModelOutput output,
        IReadOnlyList<XylModelParameter>? parameters = null)
    {
        var step = Definition.Steps.Single(s => s.Id == stepId);
        var original = step.InlineFormula ?? throw new XylModelException("请选择自由公式节点。");
        var defaults = original.Parameters.ToDictionary(p => p.Name, StringComparer.Ordinal);
        foreach (var parameter in parameters ?? []) defaults[parameter.Name] = parameter;
        var formula = XylInlineFormula.Create(original.Name, output, defaults.Values.ToArray())
            with { Description = original.Description };
        // 保留现有绑定；若公式删除了已连接端口，原子提交会拒绝修改。
        var replacement = step with { InlineFormula = formula };
        Apply(resources, Definition with
        { Steps = Definition.Steps.Select(s => s.Id == stepId ? replacement : s).ToArray() });
    }
}