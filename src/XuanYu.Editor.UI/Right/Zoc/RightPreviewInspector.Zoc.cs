using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Pages;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.UI.Right;

public sealed partial class RightPreviewInspector
{
    private Workbench? _zocWorkbench;
    private TextBlock? _zocStats;

    internal void BindZoc(Workbench workbench)
    {
        _zocWorkbench = workbench;
        workbench.Changed += RefreshZocStats;
        RefreshTransform();
    }

    private Control AppendZocGroup(Control editor)
    {
        if (_zocWorkbench is not { } wb) return editor;
        var group = CreateGroup("控制域 · Fluid ZOC");
        group.AddText("参与方式", "绑定时登记末级 GUID");
        var style = wb.Zoc.Style;
        var options = new Grid
        {
            ColumnDefinitions = new("*,*"), RowDefinitions = new("Auto,Auto,Auto"),
            Margin = new Thickness(8, 0)
        };
        AddCheck("实心填充", style.Fill, s => wb.SetZocStyle(wb.Zoc.Style with { Fill = s }));
        AddCheck("外部轮廓", style.Outline, s => wb.SetZocStyle(wb.Zoc.Style with { Outline = s }));
        AddCheck("相交填充", style.Overlap, s => wb.SetZocStyle(wb.Zoc.Style with { Overlap = s }));
        AddCheck("接触边界", style.Contact, s => wb.SetZocStyle(wb.Zoc.Style with { Contact = s }));
        AddCheck("零正高水面", style.WaterSurface, s => wb.SetZocStyle(wb.Zoc.Style with { WaterSurface = s }));
        group.AddControl(options);
        var opacity = new Slider { Minimum = 0, Maximum = 100, Value = style.Opacity * 100f,
            Margin = new Thickness(8, 0) };
        var opacityLabel = new TextBlock { Text = $"透明度：{opacity.Value:0}%", FontSize = 12,
            Margin = new Thickness(8, 0) };
        opacity.ValueChanged += (_, _) =>
        {
            opacityLabel.Text = $"透明度：{opacity.Value:0}%";
            wb.SetZocStyle(wb.Zoc.Style with { Opacity = (float)(opacity.Value / 100d) });
        };
        group.AddControl(opacityLabel); group.AddControl(opacity);
        group.AddSubheading("区域统计 · 水平投影");
        _zocStats = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8, 3) };
        group.AddControl(_zocStats);
        RefreshZocStats();
        return new StackPanel { Spacing = EditorInspectorStyles.GroupGap, Children = { editor, group } };

        void AddCheck(string name, bool value, Action<bool> action)
        {
            var check = new CheckBox { Content = name, IsChecked = value,
                FontSize = 12 };
            check.Click += (_, _) => action(check.IsChecked == true);
            int index = options.Children.Count;
            Grid.SetRow(check, index / 2);
            Grid.SetColumn(check, index % 2);
            options.Children.Add(check);
        }
    }

    private void RefreshZocStats()
    {
        if (_zocWorkbench is not { } wb || _zocStats is not { } text) return;
        if (!wb.Zoc.Enabled) { text.Text = "TOP → 控制域；选中组织后绑定 A/B 槽。"; return; }
        var view = wb.ReadZoc();
        var profile = wb.Zoc.Profile;
        string unit = view.Frame.Anchor is null ? "场景单位" : "m";
        string first = Name(wb.Zoc.FirstRoot), second = Name(wb.Zoc.SecondRoot);
        if (view.SharedParticipants) { text.Text = "A/B 槽存在重复参与者，请重新绑定。"; return; }
        text.Text = $"A：{first}\n{Format(view.First, view.FirstStats, unit)}\n" +
            $"B：{second}\n{Format(view.Second, view.SecondStats, unit)}\n" +
            $"相交：{view.Comparison.Overlap.Area:0.##} {unit}²\n" +
            $"P04 参数：连接 {profile.LinkDistance:g} / 半径 {profile.Radius:g} / 网格 {profile.CellSize:g}\n" +
            $"不同空间 / 超出参考域：{view.ExcludedCount}";
        string Name(Guid? id) => id is Guid value ? wb.World.Find(value)?.Name ?? "已不存在" : "未绑定";
    }

    private static string Format(ZocRegion region, ZocStatistics stats, string unit) =>
        $"实体 {region.SourceCount} / 区域 {stats.MaskComponents}\n" +
        $"面积 {stats.Area:0.##} {unit}² / 周长 {stats.Perimeter:0.##} {unit}\n" +
        $"轴向范围 {stats.ExtentX:0.##} × {stats.ExtentY:0.##} {unit}\n" +
        $"等面积半径 {stats.EquivalentRadius:0.##} {unit}";
}