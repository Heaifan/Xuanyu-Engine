using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly ContentControl _vectorInspectorHeader = new() { Content = EmptyVectorInspector() };
    private readonly ContentControl _animationInspectorHeader = new() { Content = EditorInspectorStyles.Empty("未选中图层") };
    private readonly StackPanel _vectorFields = EditorInspectorStyles.CreateBody();
    private readonly TextBlock _lockedInspector = Hint("图层或其子层已锁定。请从图层树解锁后编辑。");

    private Control BuildLibrary() => BuildLocalLibrary();

    private Control BuildInspector()
    {
        var side = EditorInspectorStyles.CreateBody();
        side.Children.Add(_vectorInspectorHeader); side.Children.Add(_lockedInspector);
        var transform = Group("变换"); _transformGroup=transform;
        transform.AddControl(BuildTransformFields());
        var paint = Group("外观"); _paintGroup=paint;
        var form = RightRepresentationEditor.FormBody();
        form.Children.Add(InspectorField("填充",_fill)); form.Children.Add(InspectorField("描边",_stroke));
        _fill.Click += (_,_)=>Run(()=>OpenPaintPalette(_fill,"fill"));
        _stroke.Click += (_,_)=>Run(()=>OpenPaintPalette(_stroke,"stroke"));
        form.Children.Add(InspectorField("线宽",NumericInspectorInput(_lineWidth,ApplyInspectorWidth,0.1m)));
        form.Children.Add(InspectorField("不透明度",NumericInspectorInput(_opacity,ApplyInspectorOpacity,1m,"%")));
        WireInspectorNumber(_lineWidth,ApplyInspectorWidth);
        WireInspectorNumber(_opacity,ApplyInspectorOpacity);
        paint.AddControl(form); paint.AddControl(BuildInstanceControls());
        _vectorFields.Children.Add(transform); _vectorFields.Children.Add(paint);
        _vectorFields.Children.Add(BuildEditInspector());
        _lockedInspector.IsVisible = _vectorFields.IsVisible = false;
        side.Children.Add(_vectorFields);
        return Section("属性检查器", EditorInspectorStyles.Scroll(side));
    }
    private void RefreshInspectorHeader(int index)
    {
        bool selected = index>=0, locked = selected && _document.IsLayerEditLocked(index);
        _vectorFields.IsVisible = selected && !locked; _lockedInspector.IsVisible = locked;
        if (!selected)
        {
            _vectorInspectorHeader.Content = EmptyVectorInspector();
            _animationInspectorHeader.Content = EditorInspectorStyles.Empty("未选中图层");
            return;
        }
        var layer = _document.Tree[index];
        int count = _layers.SelectedIndices.Count;
        string context = count > 1 ? $"{layer.Kind} · 已选 {count} 层" : layer.Kind;
        if (locked) context += " · 已锁定";
        var snapshot = new RightInspectorSnapshot(layer.Label, "矢量图层", context, layer.Kind == "g" ? "Nodes/folder" : "Types/image", []);
        _vectorInspectorHeader.Content = new RightObjectHeader(snapshot, (key, size) => LeftSvgIcon.Create(key, size));
        _animationInspectorHeader.Content = new RightObjectHeader(snapshot, (key, size) => LeftSvgIcon.Create(key, size));
        RefreshNumericInspector(index);
    }
    private static Control EmptyVectorInspector()
    {
        var icon=LeftSvgIcon.Create("Types/image",28); icon.HorizontalAlignment=HorizontalAlignment.Center;
        var title=new TextBlock { Text="尚未选择图层",FontSize=12,FontWeight=FontWeight.SemiBold,
            Foreground=EditorTheme.TextMain,TextAlignment=TextAlignment.Center };
        var detail=Hint("从画布或图层树选择对象以编辑属性。"); detail.TextAlignment=TextAlignment.Center;
        return new StackPanel { Margin=new Thickness(EditorSpacing.Md,EditorSpacing.Xxl),Spacing=EditorSpacing.Xs,Children={icon,title,detail} };
    }
    private static RightPropertyGroup Group(string title) => new(title, (key, size) => LeftSvgIcon.Create(key, size));
    private static Grid InspectorField(string label,Control input)
    {
        var row = RightRepresentationEditor.Field(label,input); row.Height=EditorControlStyles.Height+2; return row;
    }
    private void Selected(Func<int, int> action)
    {
        PrepareEdit();
        if (_layers.SelectedIndex < 0) throw new InvalidOperationException("请先选择图层。");
        Refresh(action(_layers.SelectedIndex));
    }
}