using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private readonly StackPanel _worldEntityTools = MakePanel();
    private readonly ContentControl _worldEntityToolbar = new();
    private bool _worldEntityActive;
    private Button? _openWorldEntity;

    internal void BindWorldEntity(Action open, Action close, Action<int> navigate)
    {
        var entry = new Button { Content = ToolBrandIcon.Row("XYS 实体编辑"),
            Height = 28, MinHeight = 28, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch };
        StyleButton(entry);
        entry.Height = entry.MinHeight = 28;
        ToolTip.SetTip(entry, "编辑实体模板、组件与属性");
        entry.Click += (_, _) => open();
        _openWorldEntity = entry;
        _world.Children.Insert(0, CreateWorkspaceEntryHost(entry));
        var selector = CreateProfessionalSelector(2);
        selector.SelectionChanged += (_, _) =>
        {
            int mode = selector.SelectedIndex;
            if (mode < 0 || mode == 2) return;
            selector.SelectedIndex = 2;
            navigate(mode);
        };
        _worldEntityTools.Children.Add(selector);
        var back = new Button();
        EditorToolStyles.Configure(back, "返回世界视口", "M6 2L1 7L6 12 M1 7H14", "世界视口", toolbar: true);
        back.Click += (_, _) => close();
        _worldEntityTools.Children.Add(back);
        Divide(_worldEntityTools);
        _worldEntityToolbar.VerticalAlignment = VerticalAlignment.Center;
        _worldEntityTools.Children.Add(_worldEntityToolbar);
        RefreshWorldEntityVisibility();
    }

    internal void SetWorldEntityContent(Control? content) => _worldEntityToolbar.Content = content;

    internal void SetWorldEntityActive(bool active)
    {
        _worldEntityActive = active;
        RefreshWorldEntityVisibility();
    }

    private void RefreshWorldEntityVisibility()
    {
        bool world = _wb.CurrentId == PageId.World;
        bool edit = _wb.Project.Current is not null && !_wb.IsSimulating;
        _worldEntityTools.IsVisible = world && edit && _worldEntityActive;
        _world.IsVisible = world && !_worldEntityTools.IsVisible;
        if (_openWorldEntity is { } entry) entry.IsVisible = edit;
    }
}