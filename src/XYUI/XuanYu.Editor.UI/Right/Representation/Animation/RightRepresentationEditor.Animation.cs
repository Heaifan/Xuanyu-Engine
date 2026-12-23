using Avalonia.Controls;
using Avalonia.Layout;
using System.Globalization;
using XuanYu.Editor.Preview;
using XuanYu.Editor.UI.Left;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI.Right;

internal sealed partial class RightRepresentationEditor
{
    private readonly TextBox _animationSpeed = new();
    private readonly TextBox _animationOffset = new();
    private readonly CheckBox _animationLoop = new() { Content = "循环播放" };
    private readonly TextBlock _animationState = new();
    private RightPropertyGroup? _animationGroup;
    private SymbolAnimationSettings? _shownAnimation;

    private Control CreateAnimationControl()
    {
        var group = new RightPropertyGroup("动画播放", (key,size) => LeftSvgIcon.Create(key,size));
        _animationGroup = group;
        var body = FormBody();
        body.Children.Add(Field("倍速", _animationSpeed));
        body.Children.Add(Field("起点 (s)", _animationOffset));
        body.Children.Add(_animationLoop);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        AddButton(row,"播放",() => _scene.SetSymbolAnimationPlaying(_id,true));
        AddButton(row,"暂停",() => _scene.SetSymbolAnimationPlaying(_id,false));
        AddButton(row,"停止",() => _scene.SetSymbolAnimationPlaying(_id,false,true));
        body.Children.Add(row);
        var apply = new Button { Content = "应用起点与倍速" };
        apply.Click += (_,_) => Run(ApplyAnimation);
        body.Children.Add(apply);
        StyleHint(_animationState); body.Children.Add(_animationState);
        group.AddControl(body); group.SetExpanded(true);
        return group;
    }

    private void AddButton(StackPanel row,string title,Action action)
    {
        var button = new Button { Content = title };
        button.Click += (_,_) => Run(action);
        row.Children.Add(button);
    }

    private void ApplyAnimation()
    {
        if (!double.TryParse(_animationSpeed.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out double speed) ||
            !double.TryParse(_animationOffset.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out double offset))
            throw new FormatException("请输入有效倍速与时间，使用小数点。");
        var before = _scene.GetSymbolAnimation(_id)!.Value;
        _scene.SetSymbolAnimation(_id,new(speed,offset,_animationLoop.IsChecked == true,before.Playing));
    }

    private void RefreshAnimation()
    {
        var settings = _scene.GetSymbolAnimation(_id);
        _animationGroup!.IsVisible = settings.HasValue && _scene.GetRepresentation(_id) == EntityRepresentationKind.Symbol;
        if (settings == _shownAnimation) return;
        _shownAnimation = settings;
        if (settings is not { } value) return;
        _animationSpeed.Text = value.Speed.ToString("G",CultureInfo.InvariantCulture);
        _animationOffset.Text = value.Offset.ToString("0.###",CultureInfo.InvariantCulture);
        _animationLoop.IsChecked = value.Loop;
        _animationState.Text = (value.Playing ? "播放中" : "已暂停") + " · 模拟启动时复制设置";
    }
}