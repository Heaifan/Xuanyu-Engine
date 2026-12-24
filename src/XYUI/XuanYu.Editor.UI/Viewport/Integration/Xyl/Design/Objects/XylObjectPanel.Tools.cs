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
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        void Tool(string name, string icon, Action action, bool local = false)
        {
            var button = new Button(); EditorToolStyles.Configure(button, name, icon);
            ((StackPanel)button.Content!).Children[1].IsVisible = false;
            button.Width = 28; button.Padding = new Thickness(0);
            button.Click += (_, _) => Run(action); if (local) _professionalTools.Children.Add(button); else bar.Children.Add(button);
        }
        if (!_experimentCopy)
        {
            Tool("保存 Ctrl+S", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", SaveSelected);
            Tool("另存为", "M2 2 H11 L14 5 V14 H2 Z M5 5 H10 M5 8 H9 M9 14 L14 9", SaveSelectedAs);
            var create = new Button { Content = "新建对象 ▾" }; TopToolRow.StyleButton(create);
            var independent = new MenuItem { Header = "新建独立对象" };
            var linked = new MenuItem { Header = "绑定 XYS 对象" };
            independent.Click += (_, _) => Run(AddObject); linked.Click += (_, _) => Run(AddBoundObject);
            var choices = new ContextMenu(); choices.Items.Add(independent); choices.Items.Add(linked);
            create.Click += (_, _) => choices.Open(create); _professionalTools.Children.Add(create);
        }
        Tool("添加属性", "M8 2 V14 M2 8 H14", AddProperty, true);
        Tool(_experimentCopy ? "删除属性" : "移出 / 删除属性", "M3 4 H13 M5 4 V14 H11 V4 M6 2 H10", RemoveSelectedForMode, true);
        Tool("撤销 Ctrl+Z", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => ObjectHistory(false));
        Tool("重做 Ctrl+Y", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => ObjectHistory(true));
        foreach (var (label, action) in new (string, Action)[] { ("展开全部", () => ExpandAll(true)), ("折叠全部", () => ExpandAll(false)), ("仅当前", () => { _expanded.Clear(); if (_selected is Guid id) _expanded.Add(id); RenderRows(); PersistWorkspace(); }) })
        { var button = new Button { Content = label }; TopToolRow.StyleButton(button); button.Click += (_, _) => Run(action); _professionalTools.Children.Add(button); }
        bar.Children.Add(EditorContainerLayout.Divider());
        string[] names = ["GUI", "双栏", "源码"];
        for (int i = 0; i < names.Length; i++)
        {
            int mode = i; var button = new Button { Content = names[i] }; TopToolRow.StyleButton(button);
            button.Click += (_, _) => { SetViewMode(mode); PersistWorkspace(); };
            _viewButtons[i] = button; bar.Children.Add(button);
        }
        var inspector = new Button { Content = "检查器" }; TopToolRow.StyleButton(inspector);
        inspector.Click += (_, _) => { CaptureRightWidth(); _inspectorCollapsed = !_inspectorCollapsed; SetViewMode(_viewMode == 2 ? 1 : _viewMode); };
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