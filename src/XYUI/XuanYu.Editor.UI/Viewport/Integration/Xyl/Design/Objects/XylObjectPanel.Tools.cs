using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private readonly Button[] _viewButtons = new Button[3];
    private readonly WrapPanel _professionalTools = new();
    private Control BuildTools()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
        void Tool(string name, string icon, Action action, bool local = false, bool toolbar = false)
        {
            var button = new Button(); EditorToolStyles.Configure(button, name, icon, toolbar: toolbar, iconOnly: !toolbar);
            if (!toolbar) { button.Width = 28; button.Padding = new Thickness(0); }
            if (local) button.Margin = new Thickness(0, 0, EditorSpacing.Xs, EditorSpacing.Xs);
            button.Click += (_, _) => Run(action); if (local) _professionalTools.Children.Add(button); else bar.Children.Add(button);
        }
        if (!_experimentCopy)
        {
            Tool("保存 Ctrl+S", EditorIconPaths.Save, SaveSelected, toolbar: true);
            Tool("另存为", EditorIconPaths.SaveAs, SaveSelectedAs, toolbar: true);
            var create = new Button { Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs,
                Children = { new TextBlock { Text = "新建对象", VerticalAlignment = VerticalAlignment.Center }, EditorSelectionGlyphs.CreateDropDownIcon() } } };
            TopToolRow.StyleButton(create);
            create.Height = create.MinHeight = 28; create.Margin = new Thickness(0, 0, EditorSpacing.Xs, EditorSpacing.Xs);
            var independent = new MenuItem { Header = "新建独立对象" };
            var linked = new MenuItem { Header = "绑定 XYS 对象" };
            independent.Click += (_, _) => Run(AddObject); linked.Click += (_, _) => Run(AddBoundObject);
            var choices = new ContextMenu(); choices.Items.Add(independent); choices.Items.Add(linked);
            create.Click += (_, _) => choices.Open(create); _professionalTools.Children.Add(create);
        }
        Tool("添加属性", EditorIconPaths.Add, AddProperty, true);
        Tool(_experimentCopy ? "删除属性" : "移出 / 删除属性", EditorIconPaths.Delete, RemoveSelectedForMode, true);
        Tool("撤销 Ctrl+Z", EditorIconPaths.Undo, () => ObjectHistory(false));
        Tool("重做 Ctrl+Y", EditorIconPaths.Redo, () => ObjectHistory(true));
        Tool("展开全部", "M3 3 H13 V13 H3 Z M5 8 H11 M8 5 V11", () => ExpandAll(true), true);
        Tool("折叠全部", "M3 3 H13 V13 H3 Z M5 8 H11", () => ExpandAll(false), true);
        Tool("仅当前", "M2 2 H6 M2 2 V6 M14 2 H10 M14 2 V6 M2 14 H6 M2 14 V10 M14 14 H10 M14 14 V10", () => { _expanded.Clear(); if (_selected is Guid id) _expanded.Add(id); RenderRows(); PersistWorkspace(); }, true);
        bar.Children.Add(EditorContainerLayout.Divider());
        string[] names = ["GUI", "双栏", "源码"];
        for (int i = 0; i < names.Length; i++)
        {
            int mode = i; var button = new Button { Content = names[i] }; TopToolRow.StyleButton(button);
            button.Height = button.MinHeight = 28;
            button.Click += (_, _) => { SetViewMode(mode); PersistWorkspace(); };
            _viewButtons[i] = button; bar.Children.Add(button);
        }
        var inspector = new Button { Content = "检查器" }; TopToolRow.StyleButton(inspector);
        inspector.Height = inspector.MinHeight = 28;
        inspector.Click += (_, _) => { CaptureRightWidth(); _inspectorCollapsed = !_inspectorCollapsed; SetViewMode(_viewMode); };
        bar.Children.Add(inspector);
        return bar;
    }
    private void ObjectHistory(bool redo)
    {
        if (_sourceDraft) { if (!redo) SyncObjectSource(); return; }
        _commitField?.Invoke();
        var before = _objects.Objects.Select(o => o.Id).ToHashSet();
        if (!(redo ? _objects.Redo() : _objects.Undo())) return;
        RefreshObjectSourceRows(before); SaveConfirmedObjects(); SyncObjectSource(); PersistWorkspace();
    }
}