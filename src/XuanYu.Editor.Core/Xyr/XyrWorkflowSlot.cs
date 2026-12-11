namespace XuanYu.Editor.Xyr;

public readonly record struct XyrWorkflowSlot(Guid? Owner, bool Otherwise, int Index)
{
    public static XyrWorkflowSlot Root(int index) => new(null, false, index);
}