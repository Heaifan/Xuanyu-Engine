namespace XuanYu.Editor.Xyv;

public sealed partial class XyvPath
{
    // 实例偏移已包含锚点联动结果，重放时不再二次联动控制点。
    internal void TranslateHandleRaw(int segment,int slot,double dx,double dy)
    {
        var values=_segments[segment].Values;
        values[slot]+=(float)dx; values[slot+1]+=(float)dy;
    }
}