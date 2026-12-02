using System.Runtime.InteropServices;

namespace XuanYu.World.Ecs;

internal sealed class ComponentColumn<T> : IComponentColumn
{
    private readonly List<T> _values = [];
    private readonly T _default;

    public ComponentColumn() : this(default!) { }
    public ComponentColumn(T value) => _default = value;
    public Span<T> Values => CollectionsMarshal.AsSpan(_values);

    public void AppendDefault() => _values.Add(_default);

    public void RemoveAtSwapBack(int row)
    {
        int last = _values.Count - 1;
        if (row != last) _values[row] = _values[last];
        _values.RemoveAt(last);
    }

    public void CopyTo(int row, IComponentColumn target, int targetRow) =>
        ((ComponentColumn<T>)target)._values[targetRow] = _values[row];
}