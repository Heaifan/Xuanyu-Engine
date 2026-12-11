using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private readonly StackPanel _workflowTools = MakePanel();
    private readonly ContentControl _workflowToolbar = new() { VerticalAlignment = VerticalAlignment.Center };
    private bool _workflowActive;
    private Button? _openWorkflow;

    internal void BindWorkflow(Action open, Action close, Action<int> navigate)
    {
        var entry = new Button { Content = ToolBrandIcon.Row("XYR 机制编程") };
        StyleButton(entry);
        ToolTip.SetTip(entry, "打开机制工作流编辑视图");
        entry.Click += (_, _) => open(); _openWorkflow = entry; _simulation.Children.Insert(0, entry);
        var selector = CreateProfessionalSelector(4);
        selector.SelectionChanged += (_, _) =>
        {
            int mode = selector.SelectedIndex;
            if (mode < 0 || mode == 4) return;
            selector.SelectedIndex = 4;
            navigate(mode);
        };
        _workflowTools.Children.Add(selector);
        var back = new Button(); XyrWorkflowPanel.ConfigureWorkflowTool(back, "模拟视口", "M6 2L1 7L6 12 M1 7H14");
        back.Click += (_, _) => close(); _workflowTools.Children.Add(back); Divide(_workflowTools);
        _workflowTools.Children.Add(_workflowToolbar); RefreshWorkflowVisibility();
    }
    internal void SetWorkflowContent(Control? content) => _workflowToolbar.Content = content;
    internal void SetWorkflowActive(bool active) { _workflowActive = active; RefreshSimulationLabVisibility(); }
    private void RefreshWorkflowVisibility()
    {
        bool ready = _wb.CurrentId == PageId.Simulation && _wb.Project.Current is not null && !_wb.IsSimulating;
        _workflowTools.IsVisible = ready && _workflowActive;
        if (_openWorkflow is { } entry) entry.IsVisible = ready;
    }
}