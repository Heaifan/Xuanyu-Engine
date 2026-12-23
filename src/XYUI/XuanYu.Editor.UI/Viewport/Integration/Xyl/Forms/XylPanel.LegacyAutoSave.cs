using Avalonia.Controls;
using Avalonia.Input;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private void WireLegacyCommit(TextBox field)
    {
        field.KeyDown += (_, e) => { if (e.Key == Key.Enter) { MarkForm(); e.Handled = true; } };
        field.LostFocus += (_, _) => MarkForm();
    }

    private void ReportLegacySave()
    {
        if (_modelResources is null || _modelSession.AssetId is null)
        { ModelSourceFeedback("模型已同步 · " + _document.Model.Definition.Name, false); return; }
        try
        {
            if (_modelSession.IsDirty) _modelSession.Save(_modelResources);
            ModelSourceFeedback("已保存 · " + _document.Model.Definition.Name, false);
        }
        catch (Exception error) { ModelSourceFeedback("待保存 · " + error.Message, true); }
    }
}