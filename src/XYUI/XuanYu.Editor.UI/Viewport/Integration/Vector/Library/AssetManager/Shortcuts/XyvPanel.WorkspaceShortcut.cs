using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Popup? _workspaceMenu;
    private const double HubCellWidth = 120, HubCellHeight = 44;

    internal void HandleWorkspaceShortcut(KeyEventArgs e, Control? projectAnchor = null, int anchorMode = 1)
    {
        if (ShortcutBlocked(e)) return;
        if (_workspaceMenu is { IsOpen: true }) { HandleWorkspaceMenuKey(e); return; }
        if (!MatchesShortcut("workspace.hub", e)) return;
        Control anchor = projectAnchor ?? this;
        var focus = TopLevel.GetTopLevel(anchor)?.FocusManager?.GetFocusedElement();
        if (focus is TextBox or NumericUpDown or ComboBox) return;
        e.Handled = true;
        if (projectAnchor is null && _workspaceMode == 0 && _canvas.IsWorkspaceGestureActive) return;
        Run(() => OpenWorkspaceMenu(anchor, projectAnchor is null ? _workspaceMode : anchorMode));
    }

    private void OpenWorkspaceMenu(Control anchor, int activeMode)
    {
        var grid = new Grid { Width = HubCellWidth * 3, Height = HubCellHeight * 3,
            ColumnDefinitions = new("120,120,120"), RowDefinitions = new("44,44,44"),
            Background = Brushes.Transparent };
        Button[] choices = [HubChoice(grid, 0, "XYV", 1, 0, activeMode), HubChoice(grid, 1, "XYA", 0, 1, activeMode),
            HubChoice(grid, 2, "XYS", 1, 2, activeMode), HubChoice(grid, 3, "XYL", 2, 1, activeMode),
            HubChoice(grid, 4, "XYR", 1, 1, activeMode)];
        grid.AddHandler(KeyDownEvent, (_, e) => HandleWorkspaceMenuKey(e), RoutingStrategies.Tunnel);
        grid.PointerPressed += (_, e) => { if (ReferenceEquals(e.Source, grid)) { e.Handled = true; CloseWorkspaceMenu(); } };
        var previous = TopLevel.GetTopLevel(anchor)?.FocusManager?.GetFocusedElement();
        var popup = new Popup { Child = grid, PlacementTarget = anchor, Placement = PlacementMode.Pointer,
            HorizontalOffset = -grid.Width / 2, VerticalOffset = -grid.Height / 2,
            PlacementConstraintAdjustment = PopupPositionerConstraintAdjustment.SlideX | PopupPositionerConstraintAdjustment.SlideY,
            IsLightDismissEnabled = true, OverlayDismissEventPassThrough = false,
            ShouldUseOverlayLayer = true, WindowManagerAddShadowHint = false };
        ((ISetLogicalParent)popup).SetParent(anchor);
        popup.Closed += (_, _) =>
        {
            _workspaceMenu = null;
            popup.Child = null; ((ISetLogicalParent)popup).SetParent(null);
            if (anchor.IsVisible) previous?.Focus();
        };
        _workspaceMenu = popup;
        popup.IsOpen = true; choices[activeMode].Focus();
    }

    private Button HubChoice(Grid grid, int mode, string label, int row, int column, int activeMode)
    {
        var button = new Button { Margin = new Thickness(EditorSpacing.Xs), Focusable = true };
        StyleButton(button);
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Sm,
            Children = { new ToolBrandIcon(mode) { Width = 22, Height = 25, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = (mode + 1).ToString(), FontSize = 10, VerticalAlignment = VerticalAlignment.Center } } };
        button.Height = 38; button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Center;
        TopToolRow.Paint(button, activeMode == mode);
        ToolTip.SetTip(button, label);
        button.Click += (_, _) => SelectWorkspaceShortcut(mode);
        Place(grid, button, row, column); return button;
    }

    private void HandleWorkspaceMenuKey(KeyEventArgs e)
    {
        if (e.Handled) return;
        if (MatchesShortcut("workspace.hub", e) || e.Key == Key.Escape) { e.Handled = true; CloseWorkspaceMenu(); return; }
        if (e.KeyModifiers != KeyModifiers.None) return;
        int mode = e.Key switch
        {
            Key.D1 or Key.NumPad1 => 0, Key.D2 or Key.NumPad2 => 1,
            Key.D3 or Key.NumPad3 => 2, Key.D4 or Key.NumPad4 => 3,
            Key.D5 or Key.NumPad5 => 4, _ => -1
        };
        if (mode >= 0) { e.Handled = true; SelectWorkspaceShortcut(mode); }
    }

    private void CloseWorkspaceMenu()
    { if (_workspaceMenu is { } popup) popup.IsOpen = false; }

    private void SelectWorkspaceShortcut(int mode)
    {
        CloseWorkspaceMenu();
        if (IsVisible) SelectToolWorkspace(mode);
        else NavigateToolRequested?.Invoke(mode);
    }
}