using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XylObjectPanel
{
    private readonly Button[] _viewButtons = new Button[3];
    private Control BuildTools()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        void Tool(string name, string icon, Action action)
        {
            var button = new Button(); EditorToolStyles.Configure(button, name, icon);
            ((StackPanel)button.Content!).Children[1].IsVisible = false;
            button.Width = 28; button.Padding = new Thickness(0);
            button.Click += (_, _) => Run(action); bar.Children.Add(button);
        }
        if (!_experimentCopy)
        {
            Tool("保存 Ctrl+S", "M2 2 H12 L14 4 V14 H2 Z M5 2 V6 H11 V2 M5 14 V9 H11 V14", SaveSelected);
            Tool("另存为", "M2 2 H11 L14 5 V14 H2 Z M5 5 H10 M5 8 H9 M9 14 L14 9", SaveSelectedAs);
            Tool("新建对象", "M3 3 H13 V13 H3 Z M8 5 V11 M5 8 H11", AddObject);
        }
        Tool("添加属性", "M8 2 V14 M2 8 H14", AddProperty);
        Tool(_experimentCopy ? "删除属性" : "移出 / 删除属性", "M3 4 H13 M5 4 V14 H11 V4 M6 2 H10", RemoveSelectedForMode);
        Tool("全部展开", "M3 3 L8 8 L13 3 M3 8 L8 13 L13 8", () => ExpandAll(true));
        Tool("全部折叠", "M3 8 L8 3 L13 8 M3 13 L8 8 L13 13", () => ExpandAll(false));
        Tool("撤销 Ctrl+Z", "M6 2 L1 7 6 12 M1 7 H10 Q15 7 15 13", () => ObjectHistory(false));
        Tool("重做 Ctrl+Y", "M10 2 L15 7 10 12 M15 7 H6 Q1 7 1 13", () => ObjectHistory(true));
        bar.Children.Add(EditorContainerLayout.Divider());
        string[] names = ["GUI", "双栏", "源码"];
        for (int i = 0; i < names.Length; i++)
        {
            int mode = i; var button = new Button { Content = names[i] }; TopToolRow.StyleButton(button);
            button.Click += (_, _) => { SetViewMode(mode); PersistWorkspace(); };
            _viewButtons[i] = button; bar.Children.Add(button);
        }
        return bar;
    }
    private void ObjectHistory(bool redo)
    {
        if (_sourceDraft) { if (!redo) SyncObjectSource(); return; }
        _commitField?.Invoke();
        var before = _objects.Objects.Select(o => o.Id).ToHashSet();
        if (!(redo ? _objects.Redo() : _objects.Undo())) return;
        RefreshObjectSourceRows(before); SyncObjectSource(); PersistWorkspace();
    }
}