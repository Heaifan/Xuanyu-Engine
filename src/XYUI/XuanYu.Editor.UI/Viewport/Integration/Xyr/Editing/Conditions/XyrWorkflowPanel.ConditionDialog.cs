using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private async Task<string?> OpenConditionDialog(string expression, int line, Guid id)
    {
        if (TopLevel.GetTopLevel(this) is not Window owner) return null;
        try { return await new XyrConditionDialog(expression, line, _draft.AvailableVariables(id)).ShowDialog<string?>(owner); }
        catch (Exception error) { Notice(error.Message); return null; }
    }
}