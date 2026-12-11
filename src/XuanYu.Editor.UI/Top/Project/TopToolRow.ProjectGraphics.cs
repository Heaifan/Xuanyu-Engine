using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    internal void BindProjectGraphics(LeftProjectPanel commands, Action<SymbolDocumentKind, string> createSymbol,
        Action<int> navigate)
    {
        var brand = ToolBrandIcon.Row("XYA 资产管理");
        brand.Margin = new Thickness(0, 0, 8, 0);
        var selector = CreateProfessionalSelector(1);
        selector.SelectionChanged += (_, _) =>
        {
            int mode = selector.SelectedIndex;
            if (mode < 0 || mode == 1) return;
            selector.SelectedIndex = 1;
            navigate(mode);
        };
        _project.Children.Insert(0, brand);
        _project.Children.Insert(1, selector);
        var group = MakePanel();
        group.Children.Add(EditorContainerLayout.Divider());
        Button Command(string label, string geometry)
        {
            var button = new Button();
            EditorToolStyles.Configure(button, label, geometry, label);
            group.Children.Add(button); return button;
        }
        var primitive = Command("新建元素", "M2 2H14V14H2Z M8 5V11 M5 8H11");
        var composite = Command("新建组合", "M1 5H11V15H1Z M5 1H15V11H11");
        var import = Command("导入 SVG", "M2 9V15H14V9 M8 1V11 M4 7L8 11L12 7");
        primitive.Click += (_, _) => createSymbol(SymbolDocumentKind.Primitive, ProjectSymbolFolder(commands, SymbolDocumentKind.Primitive));
        composite.Click += (_, _) => createSymbol(SymbolDocumentKind.Composite, ProjectSymbolFolder(commands, SymbolDocumentKind.Composite));
        import.Click += async (_, _) =>
        {
            if ((commands.SelectedNode ?? commands.Snapshot) is { } node) await commands.ImportGraphicResourcesAsync(node);
        };
        _project.Children.Add(group);
        void Refresh()
        {
            bool open = _wb.Project.Current is not null;
            brand.IsVisible = !open; selector.IsVisible = open;
            group.IsVisible = open && !_wb.IsSimulating && commands.Snapshot is not null;
        }
        _wb.Project.Changed += Refresh;
        _wb.Changed += Refresh;
        commands.ResourceSelectionChanged += Refresh;
        Refresh();
    }

    internal static ComboBox CreateProfessionalSelector(int selectedIndex)
    {
        var selector = new ComboBox { MinWidth = 164, Height = EditorControlStyles.Height,
            ItemsSource = new[] { "XYV 矢量动画", "XYA 资产管理", "XYS 实体编辑", "XYL 数学实验", "XYR 机制编程" },
            SelectedIndex = selectedIndex };
        selector.ItemTemplate = new FuncDataTemplate<string>((name, _) => ToolBrandIcon.Row(name ?? ""));
        ToolTip.SetTip(selector, "切换专业工具");
        return selector;
    }

    private string ProjectSymbolFolder(LeftProjectPanel commands, SymbolDocumentKind kind)
    {
        var node = commands.SelectedNode ?? commands.Snapshot!;
        var library = _wb.Project.Resources!.Graphics;
        string directory = node.IsDirectory ? node.Path : Path.GetDirectoryName(node.Path)!;
        string folder = Path.GetRelativePath(library.DirectoryPath, directory).Replace('\\', '/');
        return VectorAssetLibrary.FolderKind(folder) == kind ? folder : VectorAssetLibrary.RootFor(kind);
    }
}