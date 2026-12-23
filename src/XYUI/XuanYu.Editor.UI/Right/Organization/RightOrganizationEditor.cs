using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Preview;

namespace XuanYu.Editor.UI.Right;

internal sealed class RightOrganizationEditor : StackPanel
{
    private readonly PreviewScene _scene;
    private readonly ComboBox _parents = new();
    private readonly CheckBox _link = new() { Content = "联动下属布局" };
    private readonly TextBlock _depth = Value(), _direct = Value(), _all = Value();
    private IReadOnlyList<OrganizationParentOption> _options = [];
    private bool _refreshing;
    public Guid EntityId { get; }

    public RightOrganizationEditor(PreviewScene scene, Guid id)
    {
        _scene = scene;
        EntityId = id;
        Spacing = 1;
        EditorSelectionStyles.ApplyCombo(_parents);
        AddRow("直属上级", _parents, 30);
        AddRow("当前层级", _depth);
        AddRow("直属下属", _direct);
        AddRow("全部下属", _all);
        _link.Margin = new Thickness(8, 2);
        _link.FontSize = 12;
        ToolTip.SetTip(_link, "仅联动同空间下属的位置；成员自身朝向、尺寸及属性保持不变。关闭后仅操作选中实体。");
        _link.Click += (_, _) => _scene.LinkOrganizationLayout = _link.IsChecked == true;
        Children.Add(_link);
        _parents.SelectionChanged += (_, _) => Apply();
        Refresh();
    }

    public void Refresh()
    {
        var info = _scene.GetOrganizationEditingInfo(EntityId);
        _refreshing = true;
        try
        {
            if (!_options.SequenceEqual(info.Parents))
            {
                _options = info.Parents;
                _parents.ItemsSource = _options;
            }
            var selected = _options.Single(option => option.Id == info.ParentId);
            if (!Equals(_parents.SelectedItem, selected)) _parents.SelectedItem = selected;
            _depth.Text = info.Depth == 0 ? "第 0 层（根实体）" : $"第 {info.Depth} 层";
            _direct.Text = $"{info.DirectChildren} 个实体";
            _all.Text = $"{info.Descendants} 个实体";
            _link.IsVisible = info.Descendants > 0;
            _link.IsChecked = _scene.LinkOrganizationLayout;
        }
        finally { _refreshing = false; }
    }

    private void Apply()
    {
        if (_refreshing || _parents.SelectedItem is not OrganizationParentOption parent) return;
        _scene.SetOrganizationParent(EntityId, parent.Id);
    }

    private void AddRow(string title, Control value, double height = 24)
    {
        var row = new Grid { Height = height, Margin = new Thickness(8, 0),
            ColumnDefinitions = new ColumnDefinitions("2*,3*") };
        row.Children.Add(new TextBlock { Text = title,
            Classes = { EditorDisplayStyles.HintClass }, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(value, 1);
        row.Children.Add(value);
        Children.Add(row);
    }

    private static TextBlock Value() => new()
    {
        Classes = { EditorDisplayStyles.ValueClass },
        TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(6, 0, 0, 0)
    };
}