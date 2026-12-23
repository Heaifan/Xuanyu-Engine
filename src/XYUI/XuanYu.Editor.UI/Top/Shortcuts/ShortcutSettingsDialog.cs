using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Top.Shortcuts;

internal static partial class ShortcutSettingsDialog
{
    internal static async Task Show(Window owner)
    {
        var prefs = ShortcutPreferences.Shared;
        var window = new Window { Title = "编辑器设置 · 快捷键", Width = 900, Height = 640,
            MinWidth = 720, MinHeight = 460, ShowInTaskbar = false, Background = EditorTheme.PanelBg,
            WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var search = new TextBox { PlaceholderText = "搜索命令名称或快捷键", MinHeight = 36 };
        var scope = CreateScope();
        var rows = new StackPanel { Spacing = 2 };
        var count = Header("");
        var notice = new TextBlock { Text = "点击绑定录入；Esc 取消；Delete 解除绑定。", Foreground = EditorTheme.TextSub, FontSize = 12, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        void RefreshRows()
        {
            rows.Children.Clear();
            string query = search.Text?.Trim() ?? "";
            string selected = (scope.SelectedItem as ListBoxItem)?.Tag as string ?? "全部";
            foreach (var command in ShortcutCatalog.Commands.Where(c =>
                (selected == "全部" || c.Scope == selected) &&
                (c.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                 c.Id.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                 (prefs.Get(c.Id)?.ToString() ?? "未绑定").Contains(query, StringComparison.OrdinalIgnoreCase))))
                rows.Children.Add(FrameRow(CreateRow(command, prefs, notice), rows.Children.Count));
            count.Text = $"显示 {rows.Children.Count} / {ShortcutCatalog.Commands.Length} 项命令";
        }
        search.TextChanged += (_, _) => RefreshRows(); scope.SelectionChanged += (_, _) => RefreshRows();
        var reset = new Button { Content = "全部恢复默认" };
        reset.Click += (_, _) => { prefs.Reset(); notice.Text = "默认快捷键已恢复。"; };
        var close = new Button { Content = "关闭", Background = EditorTheme.AccentSoft, Foreground = EditorTheme.Accent }; close.Click += (_, _) => window.Close();
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right, Children = { reset, close } };
        var header = FrameRow(MakeRow(Header("命令名称"), Header("当前绑定"), Header("操作")), -1);
        EditorControlStyles.ApplyButton(reset); EditorControlStyles.ApplyButton(close);
        var searchArea = new StackPanel { Spacing = 6, Children = { Header("搜索快捷键"), search, count } };
        var body = new Grid { RowDefinitions = new("Auto,Auto,*,Auto,Auto"), Margin = new Thickness(16), RowSpacing = 8 };
        body.Children.Add(searchArea); Grid.SetRow(header, 1); body.Children.Add(header);
        var scroll = new ScrollViewer { Content = rows }; Grid.SetRow(scroll, 2); body.Children.Add(scroll);
        Grid.SetRow(notice, 3); body.Children.Add(notice); var footerFrame = new Border { BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,0), Padding = new Thickness(0,8,0,0), Child = footer };
        Grid.SetRow(footerFrame, 4); body.Children.Add(footerFrame);
        var content = new Grid { ColumnDefinitions = new("176,*"), Children = { Sidebar(scope), body } };
        Grid.SetColumn(body, 1); window.Content = content;
        prefs.Changed += RefreshRows;
        try { RefreshRows(); await window.ShowDialog(owner); }
        finally { prefs.Changed -= RefreshRows; }
    }

    private static Grid CreateRow(ShortcutCommand command, ShortcutPreferences prefs, TextBlock notice)
    {
        string Binding() => prefs.Get(command.Id)?.ToString() ?? "未绑定";
        var key = new Button { Content = Binding(), HorizontalAlignment = HorizontalAlignment.Left, MinWidth = 100 };
        EditorControlStyles.ApplyButton(key);
        bool recording = false;
        key.Click += (_, _) => { recording = true; key.Content = "请按键…"; key.Focus(); notice.Text = $"正在录入：{command.Label}"; };
        key.LostFocus += (_, _) => { recording = false; key.Content = Binding(); };
        key.KeyDown += (_, e) =>
        {
            if (!recording) return;
            e.Handled = true;
            if (e.Key == Key.Escape) { recording = false; key.Content = Binding(); notice.Text = "已取消录入。"; return; }
            ShortcutStroke? stroke = e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None
                ? null : new ShortcutStroke(e.Key, e.KeyModifiers);
            if (prefs.TrySet(command.Id, stroke, out var error)) { recording = false; notice.Text = "已保存并立即生效。"; }
            else notice.Text = error;
        };
        var reset = RestoreButton();
        ToolTip.SetTip(reset, "恢复此命令的默认快捷键");
        reset.Click += (_, _) => notice.Text = prefs.Reset(command.Id, out var error) ? $"已恢复：{command.Label}" : error;
        return MakeRow(new TextBlock { Text = command.Label, Foreground = EditorTheme.TextMain, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, key, reset);
    }

    private static Grid MakeRow(Control label, Control binding, Control action)
    {
        var row = new Grid { ColumnDefinitions = new("*,160,48"), MinHeight = 38, ColumnSpacing = 8 };
        label.VerticalAlignment = binding.VerticalAlignment = action.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(binding, 1); Grid.SetColumn(action, 2);
        row.Children.Add(label); row.Children.Add(binding); row.Children.Add(action); return row;
    }
}