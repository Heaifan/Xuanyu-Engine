using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using XuanYu.Editor.UI.Left;
using XuanYu.World;
using XuanYu.World.Ecs;

namespace XuanYu.Editor.UI.Right;

internal sealed class RightTransformEditor : StackPanel
{
    private readonly Action<Transform> _apply;
    private Transform _current;
    private Vector3 _degrees;

    public RightTransformEditor(Transform initial, Action<Transform> apply, Action<bool>? scrub = null)
    {
        _apply = apply;
        _current = initial;
        _degrees = TransformEuler.ToDegrees(initial.Rotation);
        var group = new RightPropertyGroup("变换",
            (key, size) => LeftSvgIcon.Create(key, size));

        if (initial.Spatial.Space == SpatialSpace.Local)
            group.AddControl(VectorRow("位置", initial.Position, SetPosition, 0.1f, scrub));
        group.AddControl(VectorRow("旋转（°）", _degrees, SetRotation, 1f, scrub));
        group.AddControl(VectorRow("缩放", initial.Scale, SetScale, 0.1f, scrub));
        Children.Add(group);
    }

    private static Grid VectorRow(string title, Vector3 value,
        Action<int, float> changed, float step, Action<bool>? scrub)
    {
        var row = EditorInspectorRows.Create(title, 44, 48, spacing: 2, margin: new Thickness(0));
        var axes = new Grid { ColumnDefinitions = new("*,*,*"), ColumnSpacing = 2 };
        var x = new RightNumberField("X", value.X, step, v => changed(0, v), scrub, compact: true);
        var y = new RightNumberField("Y", value.Y, step, v => changed(1, v), scrub, compact: true);
        var z = new RightNumberField("Z", value.Z, step, v => changed(2, v), scrub, compact: true);
        Grid.SetColumn(y, 1); Grid.SetColumn(z, 2);
        axes.Children.Add(x); axes.Children.Add(y); axes.Children.Add(z);
        Grid.SetColumn(axes, 1); row.Children.Add(axes);
        return row;
    }

    private void SetPosition(int axis, float number)
    {
        var p = _current.Spatial;
        var position = SpatialPosition.FromLocal(
            axis == 0 ? number : p.X,
            axis == 1 ? number : p.Y,
            axis == 2 ? number : p.Z);
        _current = Transform.FromSpatial(position, _current.Rotation, _current.Scale);
        _apply(_current);
    }

    private void SetRotation(int axis, float number)
    {
        _degrees = Replace(_degrees, axis, number);
        _current = _current with
        {
            Rotation = TransformEuler.FromDegrees(_degrees)
        };
        _apply(_current);
    }

    private void SetScale(int axis, float number)
    {
        _current = _current with
        {
            Scale = Replace(_current.Scale, axis, number)
        };
        _apply(_current);
    }

    private static Vector3 Replace(Vector3 source, int axis, float number) =>
        axis switch
        {
            0 => source with { X = number },
            1 => source with { Y = number },
            _ => source with { Z = number }
        };
}