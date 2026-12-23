namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void ReportModelSave()
    {
        if (_experimentCopy || _resources is null || _session.AssetId is null)
        { Feedback("JSON 已同步 · " + _session.Definition.Name, false); return; }
        try
        {
            if (_session.IsDirty)
            {
                _session.Save(_resources);
                _syncing = true;
                try
                {
                    _mathName.Text = _session.Definition.Name;
                    _snapshot = _session.Source; _source.Text = _snapshot;
                }
                finally { _syncing = false; }
                IndexSource();
            }
            Feedback("已保存 · " + _session.Definition.Name, false);
        }
        catch (Exception error)
        {
            Feedback("待保存 · " + error.Message, true);
        }
    }
}