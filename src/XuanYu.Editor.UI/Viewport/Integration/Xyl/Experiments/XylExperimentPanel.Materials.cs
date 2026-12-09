using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void Refresh()
    {
        var state = _session.State;
        _seed.Text = state.Seed.ToString(); _repeats.Text = state.Repetitions.ToString(); _budget.Text = state.MaxRuns.ToString();
        _objects.Children.Clear(); _models.Children.Clear();
        foreach (var item in state.Objects) ShowObject(item);
        foreach (var item in state.Models) ShowModel(item);
        if (_showNodes) RefreshNodes();
        if (state.Objects.Length == 0) _objects.Children.Add(EmptyMaterial(false));
        if (state.Models.Length == 0) _models.Children.Add(EmptyMaterial(true));
        Preview(); RenderResults();
    }
    private void ShowObject(XylExperimentObjectMaterial item)
    {
        var o = item.Object;
        var body = new StackPanel { Margin = new Thickness(6, 4), Spacing = 2 };
        var header = MaterialHeader(o.Name, name => _session.RenameObject(o.Id, name), item.AssetId,
            false, () => _session.RemoveObject(o.Id));
        body.Children.Add(ObjectPropertyEditor(o));
        _objects.Children.Add(MaterialCard(item.AssetId, header, body, false));
    }
    private void ShowModel(XylExperimentModelEntry item)
    {
        var header = MaterialHeader(item.Name, name => _session.RenameModel(item.AssetId, name), item.AssetId,
            true, () => _session.RemoveModel(item.AssetId));
        var body = new StackPanel { Margin = new Thickness(7, 6), Spacing = 4 };
        body.Children.Add(ModelInputs(item));
        body.Children.Add(ButtonFor("编辑实验模型…", () => Run(() => EditModelCopy(item))));
        _models.Children.Add(MaterialCard(item.AssetId, header, body, true));
    }
    private Control MaterialHeader(string name, Action<string> rename, Guid assetId, bool model, Action remove)
    {
        var row = new Grid { ColumnDefinitions = new("18,*,Auto,Auto,Auto"), Margin = new Thickness(3, 3), ColumnSpacing = 4 };
        var colors = model ? XylExperimentPalette.Model : XylExperimentPalette.Object;
        Place(row, LeftSvgIcon.Create(model ? "Types/code" : "Types/xyl-object", 16), 0, 0);
        var field = Field(name, rename); field.Foreground = colors.Accent; field.FontWeight = FontWeight.SemiBold;
        field.Background = Brushes.Transparent; field.BorderBrush = Brushes.Transparent;
        ToolTip.SetTip(field, "编辑实验内名称，Enter 确认"); Place(row, field, 0, 1);
        Place(row, ExperimentTool("定位原始资产", "M8 1 V4 M8 12 V15 M1 8 H4 M12 8 H15 M8 4 L12 8 L8 12 L4 8 Z", () => Run(() => _commands?.LocateToolResource(AssetPath(assetId))), true), 0, 2);
        Place(row, ExperimentTool("打开原始资产", "M2 3 H7 L9 5 H14 V13 H2 Z M2 7 H15 L12 13", () => Run(() => { if (model) _openModel(AssetPath(assetId)); else _openObject(AssetPath(assetId)); }), true), 0, 3);
        Place(row, ExperimentTool("移出实验", "M4 4 L12 12 M12 4 L4 12", () => Run(() => Edit(remove)), true), 0, 4);
        var menu = new ContextMenu(); var item = new MenuItem { Header = "移出实验（不删除资产）" };
        item.Click += (_, _) => Run(() => Edit(remove)); menu.Items.Add(item); row.ContextMenu = menu;
        return row;
    }
    private readonly HashSet<Guid> _collapsedMaterials = [];
    private Control MaterialCard(Guid id, Control header, Control body, bool model)
    {
        var colors = model ? XylExperimentPalette.Model : XylExperimentPalette.Object;
        var head = new Grid { ColumnDefinitions = new("26,*"), Background = colors.Header };
        body.IsVisible = !_collapsedMaterials.Contains(id);
        var toggle = Disclosure(body.IsVisible, "", () =>
        {
            body.IsVisible = !body.IsVisible;
            if (body.IsVisible) _collapsedMaterials.Remove(id); else _collapsedMaterials.Add(id);
            return body.IsVisible;
        });
        toggle.Width = 24;
        Place(head, toggle, 0, 0); Place(head, header, 0, 1);
        return new Border { Margin = new Thickness(6, 5, 6, 0), BorderBrush = colors.Border,
            BorderThickness = new Thickness(1), CornerRadius = EditorControlStyles.Radius, ClipToBounds = true,
            Child = new StackPanel { Children = { head, body } } };
    }
}