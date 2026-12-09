using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void RenameNodeMaterial((bool Model, Guid Id) key, string name)
    {
        var field = new TextBox { Text = name };
        ExperimentDialog("重命名实验材料", field, () => Edit(() =>
        {
            if (key.Model) _session.RenameModel(key.Id, field.Text ?? "");
            else _session.RenameObject(key.Id, field.Text ?? "");
        }));
    }
}