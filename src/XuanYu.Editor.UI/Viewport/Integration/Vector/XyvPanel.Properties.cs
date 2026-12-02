using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly ContentControl _vectorInspectorHeader = new() { Content = EditorInspectorStyles.Empty("未选中图层") };
    private readonly ContentControl _animationInspectorHeader = new() { Content = EditorInspectorStyles.Empty("未选中图层") };

    private Control BuildLibrary()
    {
        var side = new StackPanel { Spacing = 0 };
        side.Children.Add(BuildLocalLibrary());
        return Section("图形资源库", new ScrollViewer { Content = side });
    }

    private Control BuildInspector()
    {
        var side = EditorInspectorStyles.CreateBody();
        side.Children.Add(_vectorInspectorHeader);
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
        paint.AddControl(BuildInstanceControls());
        var transform = Group("变换"); _transformGroup=transform; transform.AddSubheading("相对位移");
        transform.AddControl(new RightNumberField("X", _dx, .1f, value => _dx = value, wide: true));
        transform.AddControl(new RightNumberField("Y", _dy, .1f, value => _dy = value, wide: true));
        AddApply(transform, "应用平移", () => Selected(i => { _document.Translate(i, _dx, _dy); return i; }));
        paint.SetExpanded(false); transform.SetExpanded(false);
        side.Children.Add(paint); side.Children.Add(transform);
        side.Children.Add(BuildEditInspector());
        return Section("属性检查器", EditorInspectorStyles.Scroll(side));
    }

    private void RefreshInspectorHeader(int index)
    {
        if (index < 0)
        {
            _vectorInspectorHeader.Content = EditorInspectorStyles.Empty("未选中图层");
            _animationInspectorHeader.Content = EditorInspectorStyles.Empty("未选中图层");
            return;
        }
        var layer = _document.Tree[index];
        int count = _layers.SelectedIndices.Count;
        string context = count > 1 ? $"{layer.Kind} · 已选 {count} 层" : layer.Kind;
        var snapshot = new RightInspectorSnapshot(layer.Label, "矢量图层", context, "Types/image", []);
        _vectorInspectorHeader.Content = new RightObjectHeader(snapshot, (key, size) => LeftSvgIcon.Create(key, size));
        _animationInspectorHeader.Content = new RightObjectHeader(snapshot, (key, size) => LeftSvgIcon.Create(key, size));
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