using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Flyout? _workspaceMenu;

    internal void HandleWorkspaceShortcut(KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None) return;
        if (_workspaceMenu is { IsOpen: true }) { HandleWorkspaceMenuKey(e); return; }
        if (e.Key != Key.Tab) return;
        var focus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (focus is TextBox or NumericUpDown or ComboBox) return;
        e.Handled = true;
        if (_workspaceMode == 0 && _canvas.IsWorkspaceGestureActive) return;
        Run(OpenWorkspaceMenu);
    }

    private void OpenWorkspaceMenu()
    {
        var grid = new Grid { ColumnDefinitions = new("128,128,128"), RowDefinitions = new("40,40,24") };
        Button Choice(int mode, string label, int row, int column)
        {
            var button = new Button { Margin = new Thickness(2) };
            StyleButton(button);
            button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5,
                Children = { new ToolBrandIcon(mode) { Width = 20, Height = 22, VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center } } };
            button.Height = 36; button.Focusable = true;
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            TopToolRow.Paint(button, _workspaceMode == mode);
            button.Click += (_, _) => SelectWorkspaceShortcut(mode);
            Place(grid, button, row, column); return button;
        }
        var vector = Choice(0, "1 · XYV", 1, 0);
        var assets = Choice(1, "2 · XYA", 0, 1);
        var entities = Choice(2, "3 · XYS", 1, 2);
        var center = Hint("Tab · 工具"); center.HorizontalAlignment = HorizontalAlignment.Center;
        center.VerticalAlignment = VerticalAlignment.Center; Place(grid, center, 1, 1);
        var footer = Hint("Esc / Tab 取消"); footer.HorizontalAlignment = HorizontalAlignment.Center;
        Grid.SetColumnSpan(footer, 3); Place(grid, footer, 2);
        ToolTip.SetTip(vector, "XYV 矢量与动画"); ToolTip.SetTip(assets, "XYA 资产管理");
        ToolTip.SetTip(entities, "XYS 实体编辑");
        grid.AddHandler(KeyDownEvent, (_, e) => HandleWorkspaceMenuKey(e), RoutingStrategies.Tunnel);
        var flyout = new Flyout { Content = grid, ShowMode = FlyoutShowMode.Standard };
        _workspaceMenu = flyout;
        flyout.ShowAt(this, true);
        new[] { vector, assets, entities }[_workspaceMode].Focus();
    }

    private void HandleWorkspaceMenuKey(KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None) return;
        int mode = e.Key switch
        {
            Key.D1 or Key.NumPad1 => 0, Key.D2 or Key.NumPad2 => 1,
            Key.D3 or Key.NumPad3 => 2, _ => -1
        };
        if (mode >= 0) { e.Handled = true; SelectWorkspaceShortcut(mode); }
        else if (e.Key is Key.Tab or Key.Escape) { e.Handled = true; _workspaceMenu?.Hide(); }
    }

    private void SelectWorkspaceShortcut(int mode)
    {
        _workspaceMenu?.Hide();
        if (mode == _workspaceMode) return;
        _toolMode.SelectedIndex = mode;
        if (_workspaceMode == mode)
        {
            if (mode == 0) _canvas.Focus(); else Focus();
        }
    }
}