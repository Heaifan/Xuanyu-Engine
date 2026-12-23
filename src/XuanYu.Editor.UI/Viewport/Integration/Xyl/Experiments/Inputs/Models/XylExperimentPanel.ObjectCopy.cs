using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private XylObjectPanel? _localObjectEditor;
    private void EditObjectCopy(XylExperimentObjectMaterial item)
    {
        if (_running is not null) throw new InvalidOperationException("请先结束实验。");
        var editor = new XylObjectPanel(_status, true);
        editor.OpenExperimentCopy(item.Object, source =>
        {
            _session.ApplyObjectCopy(item.Object.Id, source);
            CloseObjectCopy(true, item.Object.Name);
        });
        _localObjectEditor = editor;
        _showObjectCopy(editor, () => CloseObjectCopy(false, item.Object.Name));
        SetOperationNotice("正在编辑对象副本：" + item.Object.Name, neutral: true);
    }
    private void CloseObjectCopy(bool applied, string name)
    {
        _localObjectEditor?.StopExperimentCopy();
        _localObjectEditor = null;
        _returnFromCopy();
        if (applied) { Refresh(); AutoSaveExperiment(); }
        SetOperationNotice((applied ? "对象副本已应用：" : "已取消对象副本编辑：") + name, neutral: !applied);
        _status(applied ? "实验对象副本已应用 · " + WorkspaceCaption : "已取消实验对象副本编辑 · " + WorkspaceCaption);
    }
}