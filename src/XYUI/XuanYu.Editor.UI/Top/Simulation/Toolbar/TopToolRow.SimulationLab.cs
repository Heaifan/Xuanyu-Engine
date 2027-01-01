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
        var labEntry = new Button { Content = new ToolBrandIcon(3) { Width = 20, Height = 22 },
            Height = 36, MinHeight = 36, HorizontalAlignment = HorizontalAlignment.Stretch };
        StyleButton(labEntry);
        labEntry.Height = labEntry.MinHeight = 36;
        ToolTip.SetTip(labEntry, "打开数学实验视图");
        labEntry.Click += (_, _) => open();
        _openSimulationLab = labEntry;
        Grid.SetColumn(labEntry, 0);
        _simulationEntryGrid.Children.Add(labEntry);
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
        EditorToolStyles.Configure(back, "返回模拟世界视口", EditorIconPaths.Back, "模拟视口", toolbar: true);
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
        _globalSimulation.IsVisible = !_simulationLabTools.IsVisible;
        RefreshWorkflowVisibility();
        _simulation.IsVisible = simulation && !_simulationLabTools.IsVisible && !_workflowTools.IsVisible;
        if (_openSimulationLab is { } entry) entry.IsVisible = open;
    }
}