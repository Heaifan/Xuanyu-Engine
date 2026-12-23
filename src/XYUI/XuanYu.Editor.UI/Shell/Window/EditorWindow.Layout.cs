using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private Grid BuildWorkspace(Control viewport)
    {
        var bottom = new LogPanel(_wb);
        Control center = BuildProjectCenter(viewport);
        Control right = BuildProjectRight();
        var workspace = new Grid
        {
            ColumnDefinitions = new("260,6,*,6,248"),
            RowDefinitions = new("*,6,180"),
            Margin = new Thickness(4)
        };
        workspace.ColumnDefinitions[0].MinWidth = 180;
        workspace.ColumnDefinitions[2].MinWidth = 320;
        workspace.ColumnDefinitions[4].MinWidth = 190;
        _leftPanelColumn = workspace.ColumnDefinitions[0];
        _rightPanelColumn = workspace.ColumnDefinitions[4];
        workspace.RowDefinitions[0].MinHeight = 160;
        workspace.RowDefinitions[2].MinHeight = 100;
        Grid.SetColumn(_leftPanel, 0); Grid.SetRowSpan(_leftPanel, 3);
        Grid.SetColumn(center, 2);
        Grid.SetColumn(right, 4);
        Grid.SetColumn(bottom, 2); Grid.SetRow(bottom, 2);
        Grid.SetColumnSpan(bottom, 3);
        var leftSplit = MakeSplitter(GridResizeDirection.Columns);
        var rightSplit = MakeSplitter(GridResizeDirection.Columns);
        var bottomSplit = MakeSplitter(GridResizeDirection.Rows);
        Grid.SetColumn(leftSplit, 1); Grid.SetRowSpan(leftSplit, 3);
        Grid.SetColumn(rightSplit, 3);
        _leftPanelSplitter = leftSplit;
        _rightPanelSplitter = rightSplit;
        Grid.SetColumn(bottomSplit, 2); Grid.SetRow(bottomSplit, 1);
        Grid.SetColumnSpan(bottomSplit, 3);
        workspace.Children.Add(_leftPanel);
        workspace.Children.Add(center);
        workspace.Children.Add(right);
        workspace.Children.Add(bottom);
        workspace.Children.Add(leftSplit);
        workspace.Children.Add(rightSplit);
        workspace.Children.Add(bottomSplit);
        BindBottomFold(bottom, workspace, bottomSplit);
        AttachTools(workspace, bottom, bottomSplit, center, right, leftSplit, rightSplit);
        AttachSimulationTimeline(workspace, bottom, bottomSplit, leftSplit);
        KeyDown += (_, e) =>
        {
            if (ShortcutBlocked(e)) return;
            if (MatchesShortcut("layout.maximize", e)) { e.Handled = true; ToggleWorkspaceMaximize(workspace); return; }
            if (WorkspaceMaximized && (MatchesShortcut("layout.left", e) || MatchesShortcut("layout.right", e) || MatchesShortcut("layout.bottom", e))) { e.Handled = true; return; }
            if (MatchesShortcut("layout.left", e)) { e.Handled = true; ToggleSidePanel(true); return; }
            if (MatchesShortcut("layout.right", e)) { e.Handled = true; ToggleSidePanel(false); return; }
            if (!MatchesShortcut("layout.bottom", e)) return;
            e.Handled = true;
            if (_timelineShown) _timelinePanel.ToggleFold();
            else _workspaceLog.SetFolded(!_workspaceLog.IsFolded);
        };
        return workspace;
    }

    private static GridSplitter MakeSplitter(GridResizeDirection direction) => new()
    {
        ResizeDirection = direction,
        ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        ShowsPreview = true,
        Background = EditorTheme.Border
    };

    private static void BindBottomFold(LogPanel bottom, Grid grid, GridSplitter splitter)
    {
        double expandedHeight = 180d;
        RowDefinition space = grid.RowDefinitions[1];
        RowDefinition panel = grid.RowDefinitions[2];
        bottom.FoldChanged += folded =>
        {
            if (folded)
            {
                expandedHeight = Math.Max(100d, panel.ActualHeight);
                double height = EditorContainerStyles.HeaderHeight + bottom.BorderThickness.Top + bottom.BorderThickness.Bottom;
                panel.MinHeight = height;
                panel.Height = new GridLength(height);
                space.Height = new GridLength(0d);
                splitter.IsVisible = false;
            }
            else
            {
                panel.MinHeight = 100d;
                panel.Height = new GridLength(expandedHeight);
                space.Height = new GridLength(EditorContainerStyles.SplitterSize);
                splitter.IsVisible = true;
            }
        };
    }
}
