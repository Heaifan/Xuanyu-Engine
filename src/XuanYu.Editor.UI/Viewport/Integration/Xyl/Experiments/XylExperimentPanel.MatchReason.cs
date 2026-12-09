using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private string MatchReason(XylExperimentPair pair, XylModelParameter parameter, bool explicitInput, XylExperimentInput source)
    {
        if (explicitInput) return " · 手动设置";
        if (source is XylExperimentInput.Bound) return " · 自动匹配";
        var item = _session.State.Objects.FirstOrDefault(o => o.Object.Id == pair.ObjectId)?.Object;
        if (item is null) return " · 无对象";
        var p = item.Properties.FirstOrDefault(p => p.Name == parameter.Name);
        if (p is null) return " · 无同名属性";
        if (p.Value.IsBoolean != parameter.DefaultValue.IsBoolean) return " · 类型不同";
        return " · 单位不同";
    }
}