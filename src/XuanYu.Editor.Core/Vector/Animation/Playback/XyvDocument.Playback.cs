namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public XyvPlayback CreatePlayback() => new(_state.Root, Animations, _compileVisual);
}