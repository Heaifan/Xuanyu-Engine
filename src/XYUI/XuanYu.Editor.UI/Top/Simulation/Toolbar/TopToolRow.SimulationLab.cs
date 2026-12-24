using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private readonly StackPanel _simulationLabTools = MakePanel();
    private readonly ContentControl _simulationLabToolbar = new();
    private bool _simulationLabActive;
    private Button? _openSimulationLab;

    internal void BindSimulationLab(Action open, Action close, Action<int> navigate)
    {
        var labEntry = new Button { Content = ToolBrandIcon.Toolbar("XYL 数学实验"),
            Height = 28, MinHeight = 28 };
        StyleButton(labEntry);
        ToolTip.SetTip(entry, "打开数学实验视图");
        labEntry.Click += (_, _) => open();
        _openSimulationLab = labEntry;
        var workflowEntry = new Button { Content = ToolBrandIcon.Toolbar("XYR 机制编程"),
            Height = 28, MinHeight = 28 };
        StyleButton(workflowEntry);
        workflowEntry.Click += (_, _) => navigate(4);
        var entries = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 4,
            Children = { labEntry, workflowEntry } };
        Grid.SetColumn(workflowEntry, 1);
        _simulation.Children.Insert(0, CreateWorkspaceEntryHost(entries));
        var selector = CreateProfessionalSelector(3);
        selector.SelectionChanged += (_, _) =>
        {
            int mode = selector.SelectedIndex;
            if (mode < 0 || mode == 3) return;
            selector.SelectedIndex = 3;
            navigate(mode);
        };
        _simulationLabTools.Children.Add(selector);
        var back = new Button();
        EditorToolStyles.Configure(back, "返回模拟世界视口", "M6 2L1 7L6 12 M1 7H14", "模拟视口", toolbar: true);
        back.Click += (_, _) => close();
        _simulationLabTools.Children.Add(back);
        Divide(_simulationLabTools);
        _simulationLabToolbar.VerticalAlignment = VerticalAlignment.Center;
        _simulationLabTools.Children.Add(_simulationLabToolbar);
        RefreshSimulationLabVisibility();
    }

    internal void SetSimulationLabContent(Control? content) => _simulationLabToolbar.Content = content;

    internal void SetSimulationLabActive(bool active)
    {
        _simulationLabActive = active;
        RefreshSimulationLabVisibility();
    }

    private void RefreshSimulationLabVisibility()
    {
        bool simulation = _wb.CurrentId == PageId.Simulation;
        bool open = _wb.Project.Current is not null;
        _simulationLabTools.IsVisible = simulation && open && _simulationLabActive;
        RefreshWorkflowVisibility();
        _simulation.IsVisible = simulation && !_simulationLabTools.IsVisible && !_workflowTools.IsVisible;
        if (_openSimulationLab is { } entry) entry.IsVisible = open;
    }
}