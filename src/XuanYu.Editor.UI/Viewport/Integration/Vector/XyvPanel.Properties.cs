using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private Control BuildLibrary()
    {
        var side = new StackPanel { Spacing = 0 };
        var shapes = new WrapPanel { Margin = new Thickness(8, 3) };
        AddShapes(shapes);
        var basic = Group("基础图形"); basic.AddControl(shapes); side.Children.Add(basic);
        side.Children.Add(BuildLocalLibrary());
        foreach (string label in new[] { "线条与箭头", "陆军兵牌", "海军兵牌", "空军兵牌" })
        {
            var group = Group(label); group.AddControl(Hint("待后续资产集成"));
            group.SetExpanded(false); side.Children.Add(group);
        }
        return Section("图形资源库", new ScrollViewer { Content = side });
    }

    private void AddShapes(Panel bar)
    {
        Add(bar, "矩形", () => InsertShape(XyvTool.Rectangle));
        Add(bar, "圆形", () => InsertShape(XyvTool.Circle));
        Add(bar, "直线", () => InsertShape(XyvTool.Line));
    }

    private Control BuildInspector()
    {
        var side = new StackPanel();
        side.Children.Add(Hint("先选择图层，再应用属性"));
        var paint = Group("外观"); _paintGroup=paint; var form = RightRepresentationEditor.FormBody();
        form.Children.Add(RightRepresentationEditor.Field("填充", _fill));
        form.Children.Add(RightRepresentationEditor.Field("描边", _stroke));
        _fill.Click += (_,_)=>Run(()=>OpenPaintPalette(_fill,"fill"));
        _stroke.Click += (_,_)=>Run(()=>OpenPaintPalette(_stroke,"stroke"));
        form.Children.Add(RightRepresentationEditor.Field("线宽",_lineWidth));
        paint.AddControl(form); AddApply(paint,"应用线宽",()=>
        {
            if(!TransformNumber.TryParse(_lineWidth.Text,out float width) || width<0)
                throw new InvalidOperationException("线宽必须为非负数。");
            ApplyPaint("stroke-width",width.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });
        var transform = Group("变换"); _transformGroup=transform; transform.AddSubheading("相对位移");
        transform.AddControl(new RightNumberField("X", _dx, .1f, value => _dx = value, wide: true));
        transform.AddControl(new RightNumberField("Y", _dy, .1f, value => _dy = value, wide: true));
        AddApply(transform, "应用平移", () => Selected(i => { _document.Translate(i, _dx, _dy); return i; }));
        paint.SetExpanded(false); transform.SetExpanded(false);
        side.Children.Add(paint); side.Children.Add(transform);
        side.Children.Add(BuildEditInspector());
        return Section("属性检查器", new ScrollViewer { Content = side });
    }

    private static RightPropertyGroup Group(string title) => new(title, (key, size) => LeftSvgIcon.Create(key, size));

    private void AddApply(RightPropertyGroup group, string label, Action action)
    {
        var form = RightRepresentationEditor.FormBody(); var button = new Button { Content = label };
        button.Click += (_, _) => Run(action); form.Children.Add(RightRepresentationEditor.Field("", button));
        group.AddControl(form);
    }

    private void Selected(Func<int, int> action)
    {
        PrepareEdit();
        if (_layers.SelectedIndex < 0) throw new InvalidOperationException("请先选择图层。");
        Refresh(action(_layers.SelectedIndex));
    }
}