using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    internal void BindProjectGraphics(Action<int> navigate)
    {
        var brand = ToolBrandIcon.Row("XYA 资产管理");
        var selector = CreateProfessionalSelector(1);
        selector.MinWidth = 164;
        selector.Height = 28;
        var entry = new Grid { Children = { brand, selector } };
        var host = CreateWorkspaceEntryHost(entry);
        selector.SelectionChanged += (_, _) =>
        {
            int mode = selector.SelectedIndex;
            if (mode < 0 || mode == 1) return;
            selector.SelectedIndex = 1;
            navigate(mode);
        };
        _project.Children.Insert(0, host);
        void Refresh()
        {
            bool open = _wb.Project.Current is not null;
            brand.IsVisible = !open; selector.IsVisible = open;
        }
        _wb.Project.Changed += Refresh;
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
}